using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using EnterpriseAI.Contracts.Models;

namespace EnterpriseAI.Contracts.Abstractions
{
    public interface IConversationRepository
    {
        Task<ConversationContext> GetAsync(string conversationId, CancellationToken ct = default);
        Task SaveAsync(ConversationContext context, CancellationToken ct = default);
    }

    public interface IAuditFindingRepository
    {
        Task<IReadOnlyList<AuditFinding>> GetAllAsync(CancellationToken ct = default);
        Task<IReadOnlyList<AuditFinding>> SearchAsync(string text, CancellationToken ct = default);
    }

    public interface IDocumentRepository
    {
        Task<IReadOnlyList<EnterpriseDocument>> GetAllAsync(CancellationToken ct = default);
    }

    public interface IApprovalRepository
    {
        Task AddAsync(ApprovalRequest request, CancellationToken ct = default);
        Task<ApprovalRequest> GetAsync(string id, CancellationToken ct = default);
        Task UpdateAsync(ApprovalRequest request, CancellationToken ct = default);
        Task<IReadOnlyList<ApprovalRequest>> ListAsync(ApprovalStatus? status, CancellationToken ct = default);
    }

    public interface IAuditTrailRepository
    {
        Task AddAsync(AuditTrailEntry entry, CancellationToken ct = default);
        Task<IReadOnlyList<AuditTrailEntry>> GetRecentAsync(int count, CancellationToken ct = default);
    }

    public interface IWorkflowTaskRepository
    {
        Task AddAsync(WorkflowTask task, CancellationToken ct = default);
        Task<IReadOnlyList<WorkflowTask>> GetAllAsync(CancellationToken ct = default);
    }
}
