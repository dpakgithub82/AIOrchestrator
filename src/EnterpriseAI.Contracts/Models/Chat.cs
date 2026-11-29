using System;
using System.Collections.Generic;

namespace EnterpriseAI.Contracts.Models
{
    /// <summary>Request handed from the API layer to the AI orchestrator.</summary>
    public class ChatRequest
    {
        public string UserId { get; set; }
        public List<string> Roles { get; set; } = new List<string>();
        public string ConversationId { get; set; }
        public string Message { get; set; }
    }

    public class ChatResponse
    {
        public string ConversationId { get; set; }
        public string Intent { get; set; }
        public double IntentConfidence { get; set; }
        public string AgentName { get; set; }
        public string Answer { get; set; }
        public List<Citation> Citations { get; set; } = new List<Citation>();
        public List<string> Warnings { get; set; } = new List<string>();
        public bool RequiresApproval { get; set; }
        public string ApprovalId { get; set; }
        public int TokensUsed { get; set; }
    }

    /// <summary>A grounded source returned by RAG retrieval.</summary>
    public class Citation
    {
        public string DocumentId { get; set; }
        public string Title { get; set; }
        public string Source { get; set; }
        public string Snippet { get; set; }
        public double Score { get; set; }
    }
}
