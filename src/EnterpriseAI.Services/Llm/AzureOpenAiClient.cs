using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using EnterpriseAI.Contracts.Abstractions;
using EnterpriseAI.Contracts.Models;
using EnterpriseAI.Services.Options;
using Microsoft.Extensions.Options;

namespace EnterpriseAI.Services.Llm
{
    /// <summary>Azure OpenAI chat completions over REST (no SDK dependency). Retries on 429/5xx.</summary>
    public class AzureOpenAiClient : ILlmClient
    {
        private readonly HttpClient _http;
        private readonly AzureOpenAiOptions _opt;

        public AzureOpenAiClient(HttpClient http, IOptions<AzureOpenAiOptions> options)
        {
            _http = http;
            _opt = options.Value;
        }

        public async Task<LlmResponse> CompleteAsync(LlmRequest request, CancellationToken ct = default)
        {
            var url = _opt.Endpoint.TrimEnd('/') + "/openai/deployments/" + _opt.ChatDeployment +
                      "/chat/completions?api-version=" + _opt.ApiVersion;

            var body = JsonSerializer.Serialize(new
            {
                messages = request.Messages.Select(m => new { role = m.Role, content = m.Content }).ToArray(),
                max_tokens = request.MaxTokens,
                temperature = request.Temperature
            });

            var json = await SendWithRetryAsync(url, body, ct);
            using (var doc = JsonDocument.Parse(json))
            {
                var root = doc.RootElement;
                var content = root.GetProperty("choices")[0].GetProperty("message").GetProperty("content").GetString();
                var usage = root.GetProperty("usage");
                return new LlmResponse
                {
                    Content = content,
                    PromptTokens = usage.GetProperty("prompt_tokens").GetInt32(),
                    CompletionTokens = usage.GetProperty("completion_tokens").GetInt32()
                };
            }
        }

        private async Task<string> SendWithRetryAsync(string url, string body, CancellationToken ct)
        {
            const int maxAttempts = 3;
            for (var attempt = 1; ; attempt++)
            {
                using (var msg = new HttpRequestMessage(HttpMethod.Post, url))
                {
                    msg.Headers.Add("api-key", _opt.ApiKey);
                    msg.Content = new StringContent(body, Encoding.UTF8, "application/json");
                    var resp = await _http.SendAsync(msg, ct);
                    var text = await resp.Content.ReadAsStringAsync();
                    if (resp.IsSuccessStatusCode) return text;

                    var transient = (int)resp.StatusCode == 429 || (int)resp.StatusCode >= 500;
                    if (!transient || attempt >= maxAttempts)
                        throw new HttpRequestException("Azure OpenAI call failed: " + (int)resp.StatusCode + " " + text);
                    await Task.Delay(TimeSpan.FromSeconds(Math.Pow(2, attempt)), ct);
                }
            }
        }
    }

    public class AzureOpenAiEmbeddingClient : IEmbeddingClient
    {
        private readonly HttpClient _http;
        private readonly AzureOpenAiOptions _opt;

        public AzureOpenAiEmbeddingClient(HttpClient http, IOptions<AzureOpenAiOptions> options)
        {
            _http = http;
            _opt = options.Value;
        }

        public async Task<float[]> EmbedAsync(string text, CancellationToken ct = default)
        {
            var url = _opt.Endpoint.TrimEnd('/') + "/openai/deployments/" + _opt.EmbeddingDeployment +
                      "/embeddings?api-version=" + _opt.ApiVersion;
            using (var msg = new HttpRequestMessage(HttpMethod.Post, url))
            {
                msg.Headers.Add("api-key", _opt.ApiKey);
                msg.Content = new StringContent(JsonSerializer.Serialize(new { input = text }), Encoding.UTF8, "application/json");
                var resp = await _http.SendAsync(msg, ct);
                var json = await resp.Content.ReadAsStringAsync();
                if (!resp.IsSuccessStatusCode)
                    throw new HttpRequestException("Azure OpenAI embeddings failed: " + (int)resp.StatusCode + " " + json);

                using (var doc = JsonDocument.Parse(json))
                {
                    return doc.RootElement.GetProperty("data")[0].GetProperty("embedding")
                        .EnumerateArray().Select(e => e.GetSingle()).ToArray();
                }
            }
        }
    }
}
