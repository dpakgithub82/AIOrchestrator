using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using EnterpriseAI.Contracts.Models;

namespace EnterpriseAI.Contracts.Abstractions
{
    /// <summary>Central entry point of the AI Enablement Layer.</summary>
    public interface IAiOrchestrator
    {
        Task<ChatResponse> HandleAsync(ChatRequest request, CancellationToken ct = default);
    }

    public interface IIntentClassifier
    {
        Task<IntentResult> ClassifyAsync(string message, CancellationToken ct = default);
    }

    public interface IAgent
    {
        AgentDescriptor Descriptor { get; }
        Task<AgentResult> ExecuteAsync(AgentRequest request, CancellationToken ct = default);
    }

    public interface IAgentRegistry
    {
        void Register(IAgent agent);
        IAgent Resolve(BusinessIntent intent);
        IReadOnlyList<AgentDescriptor> List();
    }

    public interface ILlmClient
    {
        Task<LlmResponse> CompleteAsync(LlmRequest request, CancellationToken ct = default);
    }

    public interface IEmbeddingClient
    {
        Task<float[]> EmbedAsync(string text, CancellationToken ct = default);
    }

    public interface IVectorSearchClient
    {
        Task IndexAsync(IEnumerable<EnterpriseDocument> documents, CancellationToken ct = default);
        Task<IReadOnlyList<Citation>> SearchAsync(string query, int topK, IReadOnlyCollection<string> roles, CancellationToken ct = default);
    }

    public interface IRagService
    {
        Task ReindexAsync(CancellationToken ct = default);
        Task<IReadOnlyList<Citation>> RetrieveAsync(string query, IReadOnlyCollection<string> roles, int topK = 4, CancellationToken ct = default);
        string BuildContextBlock(IReadOnlyList<Citation> citations);
    }

    public interface IPromptGuard
    {
        GuardResult Inspect(string input);
    }

    public interface IResponseValidator
    {
        ValidationResult Validate(string answer, IReadOnlyList<Citation> citations, bool groundingRequired);
    }

    public interface ITokenBudgetService
    {
        bool TryConsume(string userId, int tokens);
        int GetUsedToday(string userId);
    }

    public interface IApprovalService
    {
        Task<ApprovalRequest> CreateAsync(string conversationId, string requestedBy, PendingAction action, CancellationToken ct = default);
        Task<ApprovalRequest> DecideAsync(string approvalId, string approverId, bool approve, string comment, CancellationToken ct = default);
        Task<ApprovalRequest> GetAsync(string approvalId, CancellationToken ct = default);
        Task<IReadOnlyList<ApprovalRequest>> ListAsync(ApprovalStatus? status, CancellationToken ct = default);
    }

    public interface IAuditTrailService
    {
        Task<IReadOnlyList<AuditTrailEntry>> GetRecentAsync(int count, CancellationToken ct = default);
    }

    public interface IMessageBus
    {
        Task PublishAsync(string topic, object message, CancellationToken ct = default);
    }

    /// <summary>Resolved per request from the Entra ID token (or dev headers when auth is disabled).</summary>
    public interface IUserContext
    {
        string UserId { get; }
        IReadOnlyList<string> Roles { get; }
    }
}
