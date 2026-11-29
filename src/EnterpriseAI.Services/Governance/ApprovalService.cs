using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using EnterpriseAI.Contracts.Abstractions;
using EnterpriseAI.Contracts.Models;

namespace EnterpriseAI.Services.Governance
{
    /// <summary>Human-in-the-loop gate. Agents only PROPOSE critical actions; nothing executes until an approver says yes.</summary>
    public class ApprovalService : IApprovalService
    {
        private readonly IApprovalRepository _approvals;
        private readonly IWorkflowTaskRepository _tasks;
        private readonly IMessageBus _bus;

        public ApprovalService(IApprovalRepository approvals, IWorkflowTaskRepository tasks, IMessageBus bus)
        {
            _approvals = approvals;
            _tasks = tasks;
            _bus = bus;
        }

        public async Task<ApprovalRequest> CreateAsync(string conversationId, string requestedBy, PendingAction action, CancellationToken ct = default)
        {
            var req = new ApprovalRequest
            {
                ConversationId = conversationId,
                RequestedBy = requestedBy,
                ActionType = action.ActionType,
                Description = action.Description,
                PayloadJson = action.PayloadJson
            };
            await _approvals.AddAsync(req, ct);
            await _bus.PublishAsync("approvals.requested", req, ct);
            return req;
        }

        public async Task<ApprovalRequest> DecideAsync(string approvalId, string approverId, bool approve, string comment, CancellationToken ct = default)
        {
            var req = await _approvals.GetAsync(approvalId, ct);
            if (req == null) throw new KeyNotFoundException("Approval request not found.");
            if (req.Status != ApprovalStatus.Pending) throw new InvalidOperationException("Approval request was already decided.");

            req.Status = approve ? ApprovalStatus.Approved : ApprovalStatus.Rejected;
            req.DecidedBy = approverId;
            req.DecidedUtc = DateTime.UtcNow;
            req.DecisionComment = comment;
            await _approvals.UpdateAsync(req, ct);

            if (approve) await ExecuteAsync(req, ct);
            await _bus.PublishAsync("approvals.decided", req, ct);
            return req;
        }

        public Task<ApprovalRequest> GetAsync(string approvalId, CancellationToken ct = default) { return _approvals.GetAsync(approvalId, ct); }

        public Task<IReadOnlyList<ApprovalRequest>> ListAsync(ApprovalStatus? status, CancellationToken ct = default) { return _approvals.ListAsync(status, ct); }

        private async Task ExecuteAsync(ApprovalRequest req, CancellationToken ct)
        {
            // Add a case per supported action. In real systems call the existing ASP.NET Core API / microservice here,
            // so existing business logic, validation and security still own the operation.
            if (req.ActionType == "CreateRemediationTask")
            {
                await _tasks.AddAsync(new WorkflowTask
                {
                    Title = req.Description,
                    Description = req.PayloadJson,
                    CreatedBy = req.RequestedBy,
                    ApprovedBy = req.DecidedBy
                }, ct);
            }
        }
    }

    public class AuditTrailService : IAuditTrailService
    {
        private readonly IAuditTrailRepository _repo;
        public AuditTrailService(IAuditTrailRepository repo) { _repo = repo; }
        public Task<IReadOnlyList<AuditTrailEntry>> GetRecentAsync(int count, CancellationToken ct = default) { return _repo.GetRecentAsync(count, ct); }
    }
}
