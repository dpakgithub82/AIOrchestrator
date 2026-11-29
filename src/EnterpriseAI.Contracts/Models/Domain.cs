using System;
using System.Collections.Generic;

namespace EnterpriseAI.Contracts.Models
{
    public class ConversationTurn
    {
        public string Role { get; set; }   // user | assistant
        public string Content { get; set; }
        public DateTime TimestampUtc { get; set; } = DateTime.UtcNow;
    }

    public class ConversationContext
    {
        public string ConversationId { get; set; } = Guid.NewGuid().ToString("N");
        public string UserId { get; set; }
        public List<ConversationTurn> Turns { get; set; } = new List<ConversationTurn>();
    }

    public class AuditFinding
    {
        public string Id { get; set; }
        public string Title { get; set; }
        public string Description { get; set; }
        public string Area { get; set; }
        public Severity Severity { get; set; }
        public string Status { get; set; }
        public DateTime? DueDateUtc { get; set; }
    }

    public class EnterpriseDocument
    {
        public string Id { get; set; }
        public string Title { get; set; }
        /// <summary>Origin system: SQL Server, Blob Storage, SharePoint, Snowflake, REST API.</summary>
        public string Source { get; set; }
        public string Content { get; set; }
        /// <summary>Security trimming. Empty = visible to all roles.</summary>
        public List<string> AllowedRoles { get; set; } = new List<string>();
    }

    public class ApprovalRequest
    {
        public string Id { get; set; } = Guid.NewGuid().ToString("N");
        public string ConversationId { get; set; }
        public string RequestedBy { get; set; }
        public string ActionType { get; set; }
        public string Description { get; set; }
        public string PayloadJson { get; set; }
        public ApprovalStatus Status { get; set; } = ApprovalStatus.Pending;
        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
        public string DecidedBy { get; set; }
        public DateTime? DecidedUtc { get; set; }
        public string DecisionComment { get; set; }
    }

    public class AuditTrailEntry
    {
        public string Id { get; set; } = Guid.NewGuid().ToString("N");
        public DateTime TimestampUtc { get; set; } = DateTime.UtcNow;
        public string UserId { get; set; }
        public string ConversationId { get; set; }
        public string Intent { get; set; }
        public string Agent { get; set; }
        public string Prompt { get; set; }
        public string Response { get; set; }
        public int TokensUsed { get; set; }
        /// <summary>Completed | Blocked | BudgetExceeded | PendingApproval</summary>
        public string Outcome { get; set; }
    }

    public class WorkflowTask
    {
        public string Id { get; set; } = Guid.NewGuid().ToString("N");
        public string Title { get; set; }
        public string Description { get; set; }
        public string CreatedBy { get; set; }
        public string ApprovedBy { get; set; }
        public string Status { get; set; } = "Open";
        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
    }
}
