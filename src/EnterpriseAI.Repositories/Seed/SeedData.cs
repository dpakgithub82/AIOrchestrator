using System;
using System.Collections.Generic;
using EnterpriseAI.Contracts.Models;

namespace EnterpriseAI.Repositories.Seed
{
    /// <summary>Demo data so the solution runs with zero infrastructure. Replace with real data sources.</summary>
    public static class SeedData
    {
        public static List<AuditFinding> AuditFindings()
        {
            return new List<AuditFinding>
            {
                new AuditFinding { Id = "AF-001", Title = "Segregation of duties conflict in AP", Area = "Finance", Severity = Severity.Critical, Status = "Open",
                    Description = "Two users can both create vendors and approve payments in the accounts payable system.", DueDateUtc = DateTime.UtcNow.AddDays(14) },
                new AuditFinding { Id = "AF-002", Title = "Missing access review for ERP admins", Area = "IT", Severity = Severity.High, Status = "Open",
                    Description = "Quarterly privileged access review was not performed for ERP administrator accounts.", DueDateUtc = DateTime.UtcNow.AddDays(30) },
                new AuditFinding { Id = "AF-003", Title = "Incomplete vendor due diligence files", Area = "Procurement", Severity = Severity.Medium, Status = "InProgress",
                    Description = "12 of 40 sampled vendors lack documented due diligence and conflict-of-interest declarations.", DueDateUtc = DateTime.UtcNow.AddDays(45) },
                new AuditFinding { Id = "AF-004", Title = "Backup restore test not evidenced", Area = "IT", Severity = Severity.Medium, Status = "Open",
                    Description = "No evidence that backup restores were tested during the last audit period.", DueDateUtc = DateTime.UtcNow.AddDays(60) },
                new AuditFinding { Id = "AF-005", Title = "Late expense report approvals", Area = "Finance", Severity = Severity.Low, Status = "Closed",
                    Description = "Expense reports were approved on average 9 days after submission, above the 5 day policy.", DueDateUtc = null },
                new AuditFinding { Id = "AF-006", Title = "Data retention policy not enforced in SharePoint", Area = "Compliance", Severity = Severity.High, Status = "Open",
                    Description = "Retention labels are not applied to contract libraries, leaving expired contracts accessible.", DueDateUtc = DateTime.UtcNow.AddDays(21) }
            };
        }

        public static List<EnterpriseDocument> Documents()
        {
            return new List<EnterpriseDocument>
            {
                new EnterpriseDocument { Id = "DOC-001", Title = "Procurement Policy v4", Source = "SharePoint",
                    Content = "All purchases above 10,000 USD require three competitive quotes and approval from the department head and Finance. " +
                              "Vendors must complete due diligence including sanctions screening and a signed conflict-of-interest declaration before onboarding.\n\n" +
                              "Emergency purchases may bypass the quote requirement but must be ratified by the CFO within five business days." },
                new EnterpriseDocument { Id = "DOC-002", Title = "Access Control Standard", Source = "SharePoint",
                    Content = "Privileged accounts must be reviewed quarterly by the system owner. Reviews must be documented and evidence retained for seven years.\n\n" +
                              "No single user may hold both the ability to create vendors and the ability to approve payments. Violations must be reported to Internal Audit.",
                    AllowedRoles = new List<string> { "Auditor", "Admin" } },
                new EnterpriseDocument { Id = "DOC-003", Title = "Master Services Agreement - Contoso", Source = "Blob Storage",
                    Content = "The Supplier shall deliver services in accordance with the agreed service levels. Either party may terminate for convenience with 90 days written notice.\n\n" +
                              "Payment terms are net 45 days from invoice date. Late payments accrue interest at 1.5 percent per month. The agreement renews automatically for 12 months unless notice is given 60 days before expiry." },
                new EnterpriseDocument { Id = "DOC-004", Title = "Q3 Internal Audit Summary", Source = "SQL Server",
                    Content = "Q3 testing covered Finance, IT and Procurement. Control effectiveness was rated satisfactory in Finance except for segregation of duties in accounts payable.\n\n" +
                              "IT general controls showed gaps in privileged access reviews and backup restore testing. Management responses are due within 30 days of report issuance.",
                    AllowedRoles = new List<string> { "Auditor", "Analyst", "Admin" } }
            };
        }
    }
}
