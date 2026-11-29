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
    /// <summary>Analyzes audit findings and identifies risks. Structured findings come from the existing system of record; policies come from RAG.</summary>
    public class AuditAgent : AgentBase
    {
        private readonly IAuditFindingRepository _findings;

        public AuditAgent(ILlmClient llm, IRagService rag, IAuditFindingRepository findings, IOptions<AiGovernanceOptions> options)
            : base(llm, rag, options.Value)
        {
            _findings = findings;
        }

        public override AgentDescriptor Descriptor
        {
            get
            {
                return new AgentDescriptor
                {
                    Name = "Audit Agent",
                    Intent = BusinessIntent.Audit,
                    Description = "Analyzes audit findings and identifies risks and control gaps.",
                    Capabilities = { "Summarize findings", "Risk prioritisation", "Control gap analysis" },
                    AllowedRoles = { "Auditor", "Analyst", "Admin" }
                };
            }
        }

        protected override string SystemPrompt
        {
            get { return "You are an internal audit assistant. Analyze audit findings, rate risk, and recommend remediation priorities."; }
        }

        public override async Task<AgentResult> ExecuteAsync(AgentRequest request, CancellationToken ct = default)
        {
            var related = await _findings.SearchAsync(request.Message, ct);
            if (related.Count == 0) related = (await _findings.GetAllAsync(ct)).Where(f => f.Status != "Closed").ToList();

            var citations = await Rag.RetrieveAsync(request.Message, request.Roles, 3, ct);

            var sb = new StringBuilder();
            sb.AppendLine("Audit findings:");
            foreach (var f in related.OrderByDescending(f => f.Severity))
                sb.AppendLine("- " + f.Id + " [" + f.Severity + "/" + f.Status + "] " + f.Title + " (" + f.Area + "): " + f.Description);
            sb.AppendLine();
            sb.AppendLine("Relevant policies and reports:");
            sb.AppendLine(Rag.BuildContextBlock(citations));

            // findings are also surfaced as citations so the caller can trace the data
            var all = related.Select(f => new Citation { DocumentId = f.Id, Title = f.Title, Source = "Audit system (SQL Server)", Snippet = f.Description, Score = 1 }).ToList();
            all.AddRange(citations);

            var llm = await AskAsync(request, sb.ToString(), ct);
            return new AgentResult { AgentName = Descriptor.Name, Answer = llm.Content, Citations = all, TokensUsed = llm.TotalTokens };
        }
    }
}
