using System.Collections.Generic;

namespace EnterpriseAI.Contracts.Models
{
    public class LlmMessage
    {
        public LlmMessage() { }
        public LlmMessage(string role, string content) { Role = role; Content = content; }
        public string Role { get; set; }      // system | user | assistant
        public string Content { get; set; }
    }

    public class LlmRequest
    {
        public List<LlmMessage> Messages { get; set; } = new List<LlmMessage>();
        public int MaxTokens { get; set; } = 800;
        public double Temperature { get; set; } = 0.2;
        /// <summary>agent | classify</summary>
        public string Purpose { get; set; } = "agent";
    }

    public class LlmResponse
    {
        public string Content { get; set; }
        public int PromptTokens { get; set; }
        public int CompletionTokens { get; set; }
        public int TotalTokens { get { return PromptTokens + CompletionTokens; } }
    }

    public class GuardResult
    {
        public bool IsSafe { get; set; }
        public string Reason { get; set; }
        public string SanitizedInput { get; set; }
    }

    public class ValidationResult
    {
        public bool IsValid { get; set; }
        public List<string> Warnings { get; set; } = new List<string>();
    }
}
