using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using EnterpriseAI.Contracts.Abstractions;
using EnterpriseAI.Contracts.Models;
using EnterpriseAI.Services.Options;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EnterpriseAI.Services.Orchestration
{
    /// <summary>
    /// The AI Enablement Layer entry point:
    /// guard -> budget -> context -> intent -> route to agent -> validate -> approval gate -> persist + audit.
    /// </summary>
    public class AiOrchestrator : IAiOrchestrator
    {
        private readonly IPromptGuard _guard;
        private readonly ITokenBudgetService _budget;
        private readonly IConversationRepository _conversations;
        private readonly IIntentClassifier _classifier;
        private readonly IAgentRegistry _registry;
        private readonly IResponseValidator _validator;
        private readonly IApprovalService _approvals;
        private readonly IAuditTrailRepository _auditTrail;
        private readonly IMessageBus _bus;
        private readonly AiGovernanceOptions _opt;
        private readonly ILogger<AiOrchestrator> _log;

        public AiOrchestrator(
            IPromptGuard guard, ITokenBudgetService budget, IConversationRepository conversations,
            IIntentClassifier classifier, IAgentRegistry registry, IResponseValidator validator,
            IApprovalService approvals, IAuditTrailRepository auditTrail, IMessageBus bus,
            IOptions<AiGovernanceOptions> options, ILogger<AiOrchestrator> log)
        {
            _guard = guard; _budget = budget; _conversations = conversations; _classifier = classifier;
            _registry = registry; _validator = validator; _approvals = approvals; _auditTrail = auditTrail;
            _bus = bus; _opt = options.Value; _log = log;
        }

        public async Task<ChatResponse> HandleAsync(ChatRequest request, CancellationToken ct = default)
        {
            var response = new ChatResponse();

            // 1. Prompt-injection / input validation
            var guard = _guard.Inspect(request.Message);
            if (!guard.IsSafe)
            {
                await AuditAsync(request, request.ConversationId, null, null, guard.Reason, 0, "Blocked", ct);
                response.ConversationId = request.ConversationId;
                response.Answer = guard.Reason;
                response.Warnings.Add("Blocked by AI safety policy.");
                return response;
            }
            var message = guard.SanitizedInput;

            // 2. Cost control
            if (_budget.GetUsedToday(request.UserId) >= _opt.DailyTokenBudgetPerUser)
            {
                await AuditAsync(request, request.ConversationId, null, null, "Daily token budget exceeded.", 0, "BudgetExceeded", ct);
                response.ConversationId = request.ConversationId;
                response.Answer = "Your daily AI usage budget has been reached. Please try again tomorrow or contact an administrator.";
                response.Warnings.Add("Token budget exceeded.");
                return response;
            }

            // 3. Conversation context
            var context = string.IsNullOrWhiteSpace(request.ConversationId)
                ? null : await _conversations.GetAsync(request.ConversationId, ct);
            if (context == null || context.UserId != request.UserId)
                context = new ConversationContext { UserId = request.UserId };
            response.ConversationId = context.ConversationId;

            // 4. Intent detection + routing
            var intent = await _classifier.ClassifyAsync(message, ct);
            response.Intent = intent.Intent.ToString();
            response.IntentConfidence = intent.Confidence;

            var agent = intent.Intent == BusinessIntent.Unknown ? null : _registry.Resolve(intent.Intent);
            if (agent == null)
            {
                response.Answer = "I could not match your request to a business capability. Try asking about audit findings, documents, reports or workflow tasks.";
                response.Warnings.Add("No agent matched the request.");
                await AuditAsync(request, context.ConversationId, response.Intent, null, response.Answer, 0, "Completed", ct);
                return response;
            }

            // 5. Agent authorization (role check)
            var allowed = agent.Descriptor.AllowedRoles;
            if (allowed.Count > 0 && !allowed.Any(r => request.Roles.Contains(r, StringComparer.OrdinalIgnoreCase)))
            {
                response.AgentName = agent.Descriptor.Name;
                response.Answer = "You do not have permission to use the " + agent.Descriptor.Name + ".";
                response.Warnings.Add("Authorization denied.");
                await AuditAsync(request, context.ConversationId, response.Intent, agent.Descriptor.Name, response.Answer, 0, "Blocked", ct);
                return response;
            }

            // 6. Execute agent
            var result = await agent.ExecuteAsync(new AgentRequest
            {
                UserId = request.UserId,
                Roles = request.Roles,
                Message = message,
                Context = context
            }, ct);
            _budget.TryConsume(request.UserId, result.TokensUsed);

            // 7. Hallucination / leakage validation
            var validation = _validator.Validate(result.Answer, result.Citations, result.GroundingRequired);
            response.Warnings.AddRange(validation.Warnings);
            response.AgentName = result.AgentName;
            response.Citations = result.Citations;
            response.TokensUsed = result.TokensUsed;
            response.Answer = validation.IsValid ? result.Answer : "The response could not be released: " + string.Join(" ", validation.Warnings);
            var outcome = "Completed";

            // 8. Human approval for critical operations
            if (validation.IsValid && result.PendingAction != null)
            {
                if (_opt.RequireApprovalForActions)
                {
                    var approval = await _approvals.CreateAsync(context.ConversationId, request.UserId, result.PendingAction, ct);
                    response.RequiresApproval = true;
                    response.ApprovalId = approval.Id;
                    response.Answer += "\n\nThis action needs human approval before it is executed (approval id: " + approval.Id + ").";
                    outcome = "PendingApproval";
                }
                else
                {
                    response.Warnings.Add("Approval is disabled by configuration; action was not executed by the AI layer.");
                }
            }

            // 9. Persist conversation + audit trail + event
            context.Turns.Add(new ConversationTurn { Role = "user", Content = message });
            context.Turns.Add(new ConversationTurn { Role = "assistant", Content = response.Answer });
            if (context.Turns.Count > _opt.MaxHistoryTurns * 2)
                context.Turns = context.Turns.Skip(context.Turns.Count - _opt.MaxHistoryTurns * 2).ToList();
            await _conversations.SaveAsync(context, ct);

            await AuditAsync(request, context.ConversationId, response.Intent, response.AgentName, response.Answer, result.TokensUsed, outcome, ct);
            await _bus.PublishAsync("ai.interaction.completed", new { context.ConversationId, response.AgentName, response.Intent, result.TokensUsed, outcome }, ct);
            _log.LogInformation("AI request handled by {Agent} for {User} ({Tokens} tokens)", response.AgentName, request.UserId, result.TokensUsed);

            return response;
        }

        private Task AuditAsync(ChatRequest req, string conversationId, string intent, string agent, string answer, int tokens, string outcome, CancellationToken ct)
        {
            return _auditTrail.AddAsync(new AuditTrailEntry
            {
                UserId = req.UserId,
                ConversationId = conversationId,
                Intent = intent,
                Agent = agent,
                Prompt = req.Message,
                Response = answer,
                TokensUsed = tokens,
                Outcome = outcome
            }, ct);
        }
    }
}
