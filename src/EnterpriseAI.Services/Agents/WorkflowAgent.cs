using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using EnterpriseAI.Contracts.Abstractions;
using EnterpriseAI.Contracts.Models;
using EnterpriseAI.Services.Options;
using Microsoft.Extensions.Options;

namespace EnterpriseAI.Services.Agents
{
    /// <summary>Assists with workflow automation. It PROPOSES actions; execution happens only after human approval.</summary>
    public class WorkflowAgent : AgentBase
    {
        private static readonly string[] ActionWords = { "create", "raise", "open", "assign", "schedule", "escalate" };
        private readonly IAuditFindingRepository _findings;
        private readonly IWorkflowTaskRepository _tasks;

        public WorkflowAgent(ILlmClient llm, IRagService rag, IAuditFindingRepository findings,
            IWorkflowTaskRepository tasks, IOptions<AiGovernanceOptions> options)
            : base(llm, rag, options.Value)
        {
            _findings = findings;
            _tasks = tasks;
        }

        public override AgentDescriptor Descriptor
        {
            get
            {
                return new AgentDescriptor
                {
                    Name = "Workflow Agent",
                    Intent = BusinessIntent.Workflow,
                    Description = "Assists with enterprise workflow automation (remediation tasks, escalations) with human approval.",
                    Capabilities = { "Propose remediation tasks", "Task status", "Escalation drafts" },
                    AllowedRoles = { "Auditor", "Analyst", "Admin" }
                };
            }
        }

        protected override string SystemPrompt
        {
            get { return "You are a workflow assistant. Describe the proposed workflow action and its rationale briefly. Never claim an action has already been executed."; }
        }

        public override async Task<AgentResult> ExecuteAsync(AgentRequest request, CancellationToken ct = default)
        {
            var text = request.Message.ToLowerInvariant();
            var wantsAction = ActionWords.Any(w => text.Contains(w)) && (text.Contains("task") || text.Contains("ticket") || text.Contains("remediation"));

            var related = await _findings.SearchAsync(request.Message, ct);
            var existing = await _tasks.GetAllAsync(ct);

            var sb = new StringBuilder();
            sb.AppendLine("Related findings:");
            foreach (var f in related.Take(3)) sb.AppendLine("- " + f.Id + " [" + f.Severity + "] " + f.Title);
            sb.AppendLine("Existing workflow tasks: " + existing.Count);
            foreach (var t in existing.Take(5)) sb.AppendLine("- " + t.Title + " (" + t.Status + ")");

            var llm = await AskAsync(request, sb.ToString(), ct);
            var result = new AgentResult
            {
                AgentName = Descriptor.Name,
                Answer = llm.Content,
                TokensUsed = llm.TotalTokens,
                GroundingRequired = false
            };

            if (wantsAction)
            {
                var top = related.OrderByDescending(f => f.Severity).FirstOrDefault();
                var title = top != null ? "Remediate " + top.Id + ": " + top.Title : "Follow-up task: " + Truncate(request.Message, 80);
                result.PendingAction = new PendingAction
                {
                    ActionType = "CreateRemediationTask",
                    Description = title,
                    PayloadJson = JsonSerializer.Serialize(new { findingId = top == null ? null : top.Id, requestedText = request.Message })
                };
            }
            return result;
        }

        private static string Truncate(string s, int max) { return s.Length <= max ? s : s.Substring(0, max); }
    }
}
