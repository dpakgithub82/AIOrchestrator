using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using EnterpriseAI.Contracts.Abstractions;
using EnterpriseAI.Contracts.Models;
using EnterpriseAI.Services.Llm;

namespace EnterpriseAI.Services.Rag
{
    /// <summary>Hybrid (keyword + vector) search over chunked documents held in memory. Applies role-based security trimming.</summary>
    public class InMemoryVectorSearchClient : IVectorSearchClient
    {
        private class Chunk
        {
            public EnterpriseDocument Doc;
            public string Text;
            public float[] Vector;
            public List<string> Tokens;
        }

        private readonly IEmbeddingClient _embeddings;
        private readonly object _lock = new object();
        private List<Chunk> _chunks = new List<Chunk>();

        public InMemoryVectorSearchClient(IEmbeddingClient embeddings)
        {
            _embeddings = embeddings;
        }

        public async Task IndexAsync(IEnumerable<EnterpriseDocument> documents, CancellationToken ct = default)
        {
            var list = new List<Chunk>();
            foreach (var doc in documents)
            {
                foreach (var text in doc.Content.Split(new[] { "\n\n" }, StringSplitOptions.RemoveEmptyEntries))
                {
                    list.Add(new Chunk
                    {
                        Doc = doc,
                        Text = text.Trim(),
                        Tokens = Tokenizer.Tokenize(text),
                        Vector = await _embeddings.EmbedAsync(text, ct)
                    });
                }
            }
            lock (_lock) { _chunks = list; }
        }

        public async Task<IReadOnlyList<Citation>> SearchAsync(string query, int topK, IReadOnlyCollection<string> roles, CancellationToken ct = default)
        {
            List<Chunk> snapshot;
            lock (_lock) { snapshot = _chunks; }

            var allowed = snapshot.Where(c => c.Doc.AllowedRoles == null || c.Doc.AllowedRoles.Count == 0 ||
                                              c.Doc.AllowedRoles.Any(r => roles != null && roles.Contains(r, StringComparer.OrdinalIgnoreCase))).ToList();
            if (allowed.Count == 0) return new List<Citation>();

            var qTokens = Tokenizer.Tokenize(query).Distinct().ToList();
            var qVec = await _embeddings.EmbedAsync(query, ct);

            // IDF over allowed chunks
            Func<string, double> idf = t =>
                Math.Log(1.0 + (double)allowed.Count / (1 + allowed.Count(c => c.Tokens.Contains(t))));
            var totalIdf = qTokens.Sum(idf);

            var scored = allowed.Select(c =>
            {
                var keyword = totalIdf <= 0 ? 0 : qTokens.Where(t => c.Tokens.Contains(t)).Sum(idf) / totalIdf;
                double cosine = 0;
                for (var i = 0; i < qVec.Length; i++) cosine += qVec[i] * c.Vector[i];
                return new { Chunk = c, Score = 0.6 * keyword + 0.4 * cosine };
            })
            .Where(x => x.Score >= 0.15)
            .OrderByDescending(x => x.Score)
            .Take(topK)
            .Select(x => new Citation
            {
                DocumentId = x.Chunk.Doc.Id,
                Title = x.Chunk.Doc.Title,
                Source = x.Chunk.Doc.Source,
                Snippet = x.Chunk.Text,
                Score = Math.Round(x.Score, 3)
            }).ToList();

            return scored;
        }
    }
}
