namespace EnterpriseAI.Contracts.Models
{
    public enum BusinessIntent { Unknown = 0, Audit = 1, Document = 2, Reporting = 3, Workflow = 4 }
    public enum ApprovalStatus { Pending = 0, Approved = 1, Rejected = 2 }
    public enum Severity { Low = 0, Medium = 1, High = 2, Critical = 3 }
}
