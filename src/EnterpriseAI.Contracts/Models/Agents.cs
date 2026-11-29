using System.Collections.Generic;

namespace EnterpriseAI.Contracts.Models
{
    public class AgentDescriptor
    {
        public string Name { get; set; }
        public string Description { get; set; }
        public BusinessIntent Intent { get; set; }
        public List<string> Capabilities { get; set; } = new List<string>();
        /// <summary>Roles allowed to use the agent. Empty = any authenticated user.</summary>
        public List<string> AllowedRoles { get; set; } = new List<string>();
    }

    public class AgentRequest
    {
        public string UserId { get; set; }
        public List<string> Roles { get; set; } = new List<string>();
        public string Message { get; set; }
        public ConversationContext Context { get; set; }
    }

    public class AgentResult
    {
        public string AgentName { get; set; }
        public string Answer { get; set; }
        public List<Citation> Citations { get; set; } = new List<Citation>();
        public int TokensUsed { get; set; }
        public bool GroundingRequired { get; set; } = true;
        /// <summary>Set when the agent wants to perform a business operation. Needs human approval.</summary>
        public PendingAction PendingAction { get; set; }
    }

    public class PendingAction
    {
        public string ActionType { get; set; }
        public string Description { get; set; }
        public string PayloadJson { get; set; }
    }

    public class IntentResult
    {
        public BusinessIntent Intent { get; set; }
        public double Confidence { get; set; }
        public string Rationale { get; set; }
    }
}
