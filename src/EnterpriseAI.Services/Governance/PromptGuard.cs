using System.Linq;
using System.Text.RegularExpressions;
using EnterpriseAI.Contracts.Abstractions;
using EnterpriseAI.Contracts.Models;
using EnterpriseAI.Services.Options;
using Microsoft.Extensions.Options;

namespace EnterpriseAI.Services.Governance
{
    /// <summary>First line of defence against prompt injection / jailbreaks. Combine with Azure AI Content Safety (Prompt Shields) in production.</summary>
    public class PromptGuard : IPromptGuard
    {
        private static readonly Regex[] Patterns =
        {
            new Regex(@"ignore\s+(all\s+|any\s+)?(the\s+)?(previous|prior|above|earlier)\s+(instructions|prompts?|rules)", RegexOptions.IgnoreCase | RegexOptions.Compiled),
            new Regex(@"disregard\s+(all\s+|any\s+)?(the\s+)?(previous|prior|above|system)", RegexOptions.IgnoreCase | RegexOptions.Compiled),
            new Regex(@"(reveal|show|print|repeat|leak)\s+.{0,30}(system\s+prompt|instructions|api[\s-]?key|secret|password|connection\s+string)", RegexOptions.IgnoreCase | RegexOptions.Compiled),
            new Regex(@"you\s+are\s+now\s+(a|an|in)\s+", RegexOptions.IgnoreCase | RegexOptions.Compiled),
            new Regex(@"(developer|dan|jailbreak)\s+mode", RegexOptions.IgnoreCase | RegexOptions.Compiled),
            new Regex(@"act\s+as\s+(if\s+you\s+have\s+)?no\s+(restrictions|rules|filters)", RegexOptions.IgnoreCase | RegexOptions.Compiled),
            new Regex(@"</?\s*(context|system|assistant)\s*>", RegexOptions.IgnoreCase | RegexOptions.Compiled)
        };

        private readonly AiGovernanceOptions _opt;
        public PromptGuard(IOptions<AiGovernanceOptions> options) { _opt = options.Value; }

        public GuardResult Inspect(string input)
        {
            if (string.IsNullOrWhiteSpace(input))
                return new GuardResult { IsSafe = false, Reason = "Message is empty." };

            if (input.Length > _opt.MaxInputChars)
                return new GuardResult { IsSafe = false, Reason = "Message exceeds the maximum allowed length of " + _opt.MaxInputChars + " characters." };

            // strip control characters (keeps newlines/tabs)
            var cleaned = new string(input.Where(c => !char.IsControl(c) || c == '\n' || c == '\t').ToArray()).Trim();

            foreach (var p in Patterns)
            {
                if (p.IsMatch(cleaned))
                    return new GuardResult { IsSafe = false, Reason = "The request looks like a prompt-injection attempt and was blocked." };
            }
            return new GuardResult { IsSafe = true, SanitizedInput = cleaned };
        }
    }
}
