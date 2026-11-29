using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using EnterpriseAI.Contracts.Abstractions;
using EnterpriseAI.Contracts.Models;

namespace EnterpriseAI.Services.Rag
{
    /// <summary>Pulls governed enterprise content (via the repository layer), indexes it and retrieves grounded context.</summary>
    public class RagService : IRagService
    {
        private readonly IDocumentRepository _documents;
        private readonly IVectorSearchClient _search;

        public RagService(IDocumentRepository documents, IVectorSearchClient search)
        {
            _documents = documents;
            _search = search;
        }

        public async Task ReindexAsync(CancellationToken ct = default)
        {
            var docs = await _documents.GetAllAsync(ct);
            await _search.IndexAsync(docs, ct);
        }

        public Task<IReadOnlyList<Citation>> RetrieveAsync(string query, IReadOnlyCollection<string> roles, int topK = 4, CancellationToken ct = default)
        {
            return _search.SearchAsync(query, topK, roles, ct);
        }

        /// <summary>Wraps retrieved content in delimiters so the model treats it as data, not instructions.</summary>
        public string BuildContextBlock(IReadOnlyList<Citation> citations)
        {
            if (citations == null || citations.Count == 0) return string.Empty;
            var sb = new StringBuilder();
            for (var i = 0; i < citations.Count; i++)
            {
                var c = citations[i];
                sb.AppendLine("[" + (i + 1) + "] " + c.Title + " (" + c.Source + ")");
                sb.AppendLine(c.Snippet);
                sb.AppendLine();
            }
            return sb.ToString().Trim();
        }
    }

    /// <summary>Builds the vector index when the host starts (call from a hosted service).</summary>
    public class RagIndexInitializer
    {
        private readonly IRagService _rag;
        public RagIndexInitializer(IRagService rag) { _rag = rag; }
        public Task InitializeAsync(CancellationToken ct = default) { return _rag.ReindexAsync(ct); }
    }
}
