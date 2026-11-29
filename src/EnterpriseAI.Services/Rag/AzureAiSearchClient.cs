using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using EnterpriseAI.Contracts.Abstractions;
using EnterpriseAI.Contracts.Models;
using EnterpriseAI.Services.Options;
using Microsoft.Extensions.Options;

namespace EnterpriseAI.Services.Rag
{
    /// <summary>
    /// Azure AI Search hybrid retrieval (BM25 + vector + semantic ranker) over REST.
    /// Expected index fields: id, title, source, content, contentVector (Collection(Edm.Single)), allowedRoles (Collection(Edm.String)).
    /// </summary>
    public class AzureAiSearchClient : IVectorSearchClient
    {
        private readonly HttpClient _http;
        private readonly AzureSearchOptions _opt;
        private readonly IEmbeddingClient _embeddings;

        public AzureAiSearchClient(HttpClient http, IOptions<AzureSearchOptions> options, IEmbeddingClient embeddings)
        {
            _http = http;
            _opt = options.Value;
            _embeddings = embeddings;
        }

        public async Task IndexAsync(IEnumerable<EnterpriseDocument> documents, CancellationToken ct = default)
        {
            var actions = new List<object>();
            foreach (var d in documents)
            {
                actions.Add(new Dictionary<string, object>
                {
                    { "@search.action", "mergeOrUpload" },
                    { "id", d.Id },
                    { "title", d.Title },
                    { "source", d.Source },
                    { "content", d.Content },
                    { "contentVector", await _embeddings.EmbedAsync(d.Content, ct) },
                    { "allowedRoles", d.AllowedRoles ?? new List<string>() }
                });
            }
            await PostAsync("/docs/index", new { value = actions }, ct);
        }

        public async Task<IReadOnlyList<Citation>> SearchAsync(string query, int topK, IReadOnlyCollection<string> roles, CancellationToken ct = default)
        {
            var vector = await _embeddings.EmbedAsync(query, ct);
            var roleList = string.Join(",", (roles ?? new string[0]).Select(r => r.Replace("'", "")));
            // Security trimming: documents with no roles are public; otherwise caller must hold one of the roles.
            var filter = "allowedRoles/any(r: search.in(r, '" + roleList + "')) or not allowedRoles/any()";

            var json = await PostAsync("/docs/search", new
            {
                search = query,
                top = topK,
                queryType = "semantic",
                semanticConfiguration = _opt.SemanticConfiguration,
                select = "id,title,source,content",
                filter = filter,
                vectorQueries = new[] { new { kind = "vector", vector = vector, fields = "contentVector", k = topK } }
            }, ct);

            var result = new List<Citation>();
            using (var doc = JsonDocument.Parse(json))
            {
                foreach (var item in doc.RootElement.GetProperty("value").EnumerateArray())
                {
                    var content = item.GetProperty("content").GetString() ?? string.Empty;
                    result.Add(new Citation
                    {
                        DocumentId = item.GetProperty("id").GetString(),
                        Title = item.GetProperty("title").GetString(),
                        Source = item.GetProperty("source").GetString(),
                        Snippet = content.Length > 600 ? content.Substring(0, 600) : content,
                        Score = item.TryGetProperty("@search.score", out var s) ? Math.Round(s.GetDouble(), 3) : 0
                    });
                }
            }
            return result;
        }

        private async Task<string> PostAsync(string path, object body, CancellationToken ct)
        {
            var url = _opt.Endpoint.TrimEnd('/') + "/indexes/" + _opt.IndexName + path + "?api-version=" + _opt.ApiVersion;
            using (var msg = new HttpRequestMessage(HttpMethod.Post, url))
            {
                msg.Headers.Add("api-key", _opt.ApiKey);
                msg.Content = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json");
                var resp = await _http.SendAsync(msg, ct);
                var text = await resp.Content.ReadAsStringAsync();
                if (!resp.IsSuccessStatusCode)
                    throw new HttpRequestException("Azure AI Search call failed: " + (int)resp.StatusCode + " " + text);
                return text;
            }
        }
    }
}
