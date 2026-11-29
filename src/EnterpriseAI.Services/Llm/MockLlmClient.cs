using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using EnterpriseAI.Contracts.Abstractions;
using EnterpriseAI.Contracts.Models;

namespace EnterpriseAI.Services.Llm
{
    /// <summary>Offline stand-in for Azure OpenAI so the solution runs without cloud resources.</summary>
    public class MockLlmClient : ILlmClient
    {
        public Task<LlmResponse> CompleteAsync(LlmRequest request, CancellationToken ct = default)
        {
            var prompt = string.Join("\n", request.Messages.Select(m => m.Content));
            string content;

            if (request.Purpose == "classify")
            {
                content = "Unknown";
            }
            else
            {
                var user = request.Messages.LastOrDefault(m => m.Role == "user");
                var text = user == null ? string.Empty : user.Content;
                var idx = text.IndexOf("<context>", System.StringComparison.Ordinal);
                var end = text.IndexOf("</context>", System.StringComparison.Ordinal);
                var ctx = (idx >= 0 && end > idx) ? text.Substring(idx + 9, end - idx - 9).Trim() : string.Empty;
                if (ctx.Length > 700) ctx = ctx.Substring(0, 700) + "...";

                content = string.IsNullOrWhiteSpace(ctx)
                    ? "[Mock AI] I could not find supporting enterprise information for that request."
                    : "[Mock AI - set AiGovernance:UseMockAi=false to use Azure OpenAI]\nBased on the retrieved enterprise data:\n" + ctx;
            }

            return Task.FromResult(new LlmResponse
            {
                Content = content,
                PromptTokens = TokenEstimator.Estimate(prompt),
                CompletionTokens = TokenEstimator.Estimate(content)
            });
        }
    }

    /// <summary>Deterministic bag-of-words "embedding" (feature hashing). Demo only.</summary>
    public class HashingEmbeddingClient : IEmbeddingClient
    {
        private const int Dim = 256;

        public Task<float[]> EmbedAsync(string text, CancellationToken ct = default)
        {
            var v = new float[Dim];
            foreach (var token in Tokenizer.Tokenize(text))
            {
                var h = 17;
                foreach (var c in token) h = unchecked(h * 31 + c);
                v[(h & int.MaxValue) % Dim] += 1f;
            }
            double norm = 0;
            foreach (var x in v) norm += x * x;
            norm = System.Math.Sqrt(norm);
            if (norm > 0) for (var i = 0; i < Dim; i++) v[i] = (float)(v[i] / norm);
            return Task.FromResult(v);
        }
    }
}
