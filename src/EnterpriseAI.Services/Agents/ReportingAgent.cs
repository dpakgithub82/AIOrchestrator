using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using EnterpriseAI.Contracts.Abstractions;
using EnterpriseAI.Contracts.Models;
using EnterpriseAI.Services.Options;
using Microsoft.Extensions.Options;

namespace EnterpriseAI.Services.Agents
{
    /// <summary>Generates business insights. Numbers are computed in code (never by the LLM); the LLM only narrates them.</summary>
    public class ReportingAgent : AgentBase
    {
        private readonly IAuditFindingRepository _findings;
        private readonly IWorkflowTaskRepository _tasks;

        public ReportingAgent(ILlmClient llm, IRagService rag, IAuditFindingRepository findings,
            IWorkflowTaskRepository tasks, IOptions<AiGovernanceOptions> options)
            : base(llm, rag, options.Value)
        {
            _findings = findings;
            _tasks = tasks;
        }

        public override AgentDescriptor Descriptor
        {
            get
            {
                return new AgentDescriptor
                {
                    Name = "Reporting Agent",
                    Intent = BusinessIntent.Reporting,
                    Description = "Generates business insights and management reports from governed data.",
                    Capabilities = { "KPI summaries", "Trend narration", "Executive reports" },
                    AllowedRoles = { "Auditor", "Analyst", "Admin" }
                };
            }
        }

        protected override string SystemPrompt
        {
            get { return "You are a reporting analyst. Turn the provided metrics into a short executive summary with key insights and recommended actions. Do not invent numbers."; }
        }

        public override async Task<AgentResult> ExecuteAsync(AgentRequest request, CancellationToken ct = default)
        {
            var findings = await _findings.GetAllAsync(ct);
            var tasks = await _tasks.GetAllAsync(ct);

            var sb = new StringBuilder();
            sb.AppendLine("Total findings: " + findings.Count);
            sb.AppendLine("Open (not closed): " + findings.Count(f => f.Status != "Closed"));
            foreach (var g in findings.GroupBy(f => f.Severity).OrderByDescending(g => g.Key))
                sb.AppendLine("Severity " + g.Key + ": " + g.Count());
            foreach (var g in findings.GroupBy(f => f.Area).OrderBy(g => g.Key))
                sb.AppendLine("Area " + g.Key + ": " + g.Count() + " finding(s), " + g.Count(f => f.Status != "Closed") + " open");
            sb.AppendLine("Remediation tasks created via workflow: " + tasks.Count);

            var citation = new Citation { DocumentId = "metrics", Title = "Audit findings metrics", Source = "Audit system (SQL Server)", Snippet = sb.ToString(), Score = 1 };
            var llm = await AskAsync(request, sb.ToString(), ct);

            return new AgentResult
            {
                AgentName = Descriptor.Name,
                Answer = llm.Content,
                Citations = { citation },
                TokensUsed = llm.TotalTokens
            };
        }
    }
}
