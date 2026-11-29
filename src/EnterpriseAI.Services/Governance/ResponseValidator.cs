using System.Collections.Generic;
using System.Text.RegularExpressions;
using EnterpriseAI.Contracts.Abstractions;
using EnterpriseAI.Contracts.Models;

namespace EnterpriseAI.Services.Governance
{
    /// <summary>Post-generation checks: grounding, empty output, secret/PII leakage.</summary>
    public class ResponseValidator : IResponseValidator
    {
        private static readonly Regex Secret = new Regex(@"(api[-_ ]?key|secret|password)\s*[:=]\s*\S+|AccountKey=|sk-[A-Za-z0-9]{20,}", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private static readonly Regex Ssn = new Regex(@"\b\d{3}-\d{2}-\d{4}\b", RegexOptions.Compiled);

        public ValidationResult Validate(string answer, IReadOnlyList<Citation> citations, bool groundingRequired)
        {
            var result = new ValidationResult { IsValid = true };

            if (string.IsNullOrWhiteSpace(answer))
            {
                result.IsValid = false;
                result.Warnings.Add("The model returned an empty response.");
                return result;
            }
            if (Secret.IsMatch(answer) || Ssn.IsMatch(answer))
            {
                result.IsValid = false;
                result.Warnings.Add("The response was withheld because it appeared to contain sensitive data.");
                return result;
            }
            if (groundingRequired && (citations == null || citations.Count == 0))
                result.Warnings.Add("No supporting enterprise sources were found. Treat this answer as unverified.");

            return result;
        }
    }
}
