using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using EnterpriseAI.Contracts.Abstractions;
using EnterpriseAI.Contracts.Models;

namespace EnterpriseAI.Services.Orchestration
{
    /// <summary>
    /// Two-stage intent detection: fast keyword scoring first, LLM fallback only when ambiguous (saves tokens and latency).
    /// </summary>
    public class IntentClassifier : IIntentClassifier
    {
        private static readonly Dictionary<BusinessIntent, string[]> Keywords = new Dictionary<BusinessIntent, string[]>
        {
            { BusinessIntent.Audit,    new[] { "audit", "finding", "findings", "risk", "control", "compliance", "segregation", "remediation", "deficiency", "sox" } },
            { BusinessIntent.Document, new[] { "document", "contract", "policy", "agreement", "summarize", "summary", "clause", "extract", "pdf", "terms" } },
            { BusinessIntent.Reporting,new[] { "report", "dashboard", "trend", "kpi", "metrics", "statistics", "breakdown", "insight", "count", "how many" } },
            { BusinessIntent.Workflow, new[] { "workflow", "task", "ticket", "assign", "create", "raise", "approve", "escalate", "schedule", "automate" } }
        };

        private static readonly Dictionary<BusinessIntent, string[]> Strong = new Dictionary<BusinessIntent, string[]>
        {
            { BusinessIntent.Audit,     new[] { "audit", "finding" } },
            { BusinessIntent.Document,  new[] { "contract", "document", "policy", "clause", "agreement" } },
            { BusinessIntent.Reporting, new[] { "report", "dashboard", "kpi", "trend" } },
            { BusinessIntent.Workflow,  new[] { "task", "ticket", "assign", "escalate", "workflow" } }
        };

        private readonly ILlmClient _llm;
        public IntentClassifier(ILlmClient llm) { _llm = llm; }

        public async Task<IntentResult> ClassifyAsync(string message, CancellationToken ct = default)
        {
            var text = (message ?? string.Empty).ToLowerInvariant();
            // strong keywords count double, so "create a remediation task for ..." routes to Workflow rather than Audit
            var scores = Keywords.ToDictionary(k => k.Key,
                k => k.Value.Count(w => text.Contains(w)) + Strong[k.Key].Count(w => text.Contains(w)));
            var ordered = scores.OrderByDescending(s => s.Value).ToList();
            var best = ordered[0];
            var second = ordered[1];

            if (best.Value > 0 && best.Value > second.Value)
            {
                var total = scores.Values.Sum();
                return new IntentResult
                {
                    Intent = best.Key,
                    Confidence = Math.Round((double)best.Value / total, 2),
                    Rationale = "Keyword match"
                };
            }

            // Ambiguous -> ask the model to pick exactly one label.
            var resp = await _llm.CompleteAsync(new LlmRequest
            {
                Purpose = "classify",
                MaxTokens = 5,
                Temperature = 0,
                Messages =
                {
                    new LlmMessage("system", "Classify the user's request into exactly one label: Audit, Document, Reporting, Workflow or Unknown. Reply with the label only."),
                    new LlmMessage("user", "<request>" + message + "</request>")
                }
            }, ct);

            BusinessIntent parsed;
            if (Enum.TryParse(resp.Content == null ? "" : resp.Content.Trim(), true, out parsed) && parsed != BusinessIntent.Unknown)
                return new IntentResult { Intent = parsed, Confidence = 0.6, Rationale = "LLM classification" };

            return new IntentResult { Intent = BusinessIntent.Unknown, Confidence = 0, Rationale = "No confident match" };
        }
    }
}
