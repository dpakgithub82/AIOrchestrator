using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using EnterpriseAI.Contracts.Abstractions;
using EnterpriseAI.Contracts.Models;
using EnterpriseAI.Repositories.Seed;

namespace EnterpriseAI.Repositories.InMemory
{
    // NOTE: These in-memory implementations make the solution runnable out of the box.
    // For production, add implementations backed by SQL Server (EF Core/Dapper), Blob Storage,
    // SharePoint (Graph), Snowflake or existing REST APIs, and swap the registrations in
    // RepositoryServiceCollectionExtensions. Nothing else in the solution changes.

    public class InMemoryConversationRepository : IConversationRepository
    {
        private readonly ConcurrentDictionary<string, ConversationContext> _store = new ConcurrentDictionary<string, ConversationContext>();

        public Task<ConversationContext> GetAsync(string conversationId, CancellationToken ct = default)
        {
            ConversationContext ctx;
            _store.TryGetValue(conversationId ?? string.Empty, out ctx);
            return Task.FromResult(ctx);
        }

        public Task SaveAsync(ConversationContext context, CancellationToken ct = default)
        {
            _store[context.ConversationId] = context;
            return Task.CompletedTask;
        }
    }

    public class InMemoryAuditFindingRepository : IAuditFindingRepository
    {
        private readonly List<AuditFinding> _items = SeedData.AuditFindings();

        public Task<IReadOnlyList<AuditFinding>> GetAllAsync(CancellationToken ct = default)
        {
            return Task.FromResult<IReadOnlyList<AuditFinding>>(_items.ToList());
        }

        public Task<IReadOnlyList<AuditFinding>> SearchAsync(string text, CancellationToken ct = default)
        {
            var terms = (text ?? string.Empty).ToLowerInvariant()
                .Split(new[] { ' ', ',', '.', '?', '!' }, StringSplitOptions.RemoveEmptyEntries)
                .Where(t => t.Length > 3).ToList();

            var hits = _items.Where(f =>
            {
                var hay = (f.Title + " " + f.Description + " " + f.Area).ToLowerInvariant();
                return terms.Any(t => hay.Contains(t));
            }).ToList();

            return Task.FromResult<IReadOnlyList<AuditFinding>>(hits);
        }
    }

    public class InMemoryDocumentRepository : IDocumentRepository
    {
        private readonly List<EnterpriseDocument> _items = SeedData.Documents();

        public Task<IReadOnlyList<EnterpriseDocument>> GetAllAsync(CancellationToken ct = default)
        {
            return Task.FromResult<IReadOnlyList<EnterpriseDocument>>(_items.ToList());
        }
    }

    public class InMemoryApprovalRepository : IApprovalRepository
    {
        private readonly ConcurrentDictionary<string, ApprovalRequest> _store = new ConcurrentDictionary<string, ApprovalRequest>();

        public Task AddAsync(ApprovalRequest request, CancellationToken ct = default)
        {
            _store[request.Id] = request;
            return Task.CompletedTask;
        }

        public Task<ApprovalRequest> GetAsync(string id, CancellationToken ct = default)
        {
            ApprovalRequest r;
            _store.TryGetValue(id ?? string.Empty, out r);
            return Task.FromResult(r);
        }

        public Task UpdateAsync(ApprovalRequest request, CancellationToken ct = default)
        {
            _store[request.Id] = request;
            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<ApprovalRequest>> ListAsync(ApprovalStatus? status, CancellationToken ct = default)
        {
            var q = _store.Values.AsEnumerable();
            if (status.HasValue) q = q.Where(a => a.Status == status.Value);
            return Task.FromResult<IReadOnlyList<ApprovalRequest>>(q.OrderByDescending(a => a.CreatedUtc).ToList());
        }
    }

    public class InMemoryAuditTrailRepository : IAuditTrailRepository
    {
        private readonly ConcurrentQueue<AuditTrailEntry> _entries = new ConcurrentQueue<AuditTrailEntry>();

        public Task AddAsync(AuditTrailEntry entry, CancellationToken ct = default)
        {
            _entries.Enqueue(entry);
            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<AuditTrailEntry>> GetRecentAsync(int count, CancellationToken ct = default)
        {
            return Task.FromResult<IReadOnlyList<AuditTrailEntry>>(
                _entries.OrderByDescending(e => e.TimestampUtc).Take(count).ToList());
        }
    }

    public class InMemoryWorkflowTaskRepository : IWorkflowTaskRepository
    {
        private readonly ConcurrentQueue<WorkflowTask> _tasks = new ConcurrentQueue<WorkflowTask>();

        public Task AddAsync(WorkflowTask task, CancellationToken ct = default)
        {
            _tasks.Enqueue(task);
            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<WorkflowTask>> GetAllAsync(CancellationToken ct = default)
        {
            return Task.FromResult<IReadOnlyList<WorkflowTask>>(_tasks.ToList());
        }
    }
}
