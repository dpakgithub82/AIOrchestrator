using System.Threading;
using System.Threading.Tasks;
using EnterpriseAI.Contracts.Abstractions;
using EnterpriseAI.Contracts.Models;
using EnterpriseAI.Services.Options;
using Microsoft.Extensions.Options;

namespace EnterpriseAI.Services.Agents
{
    /// <summary>Extracts, summarizes and interprets documents via RAG (SharePoint / Blob / SQL content).</summary>
    public class DocumentAgent : AgentBase
    {
        public DocumentAgent(ILlmClient llm, IRagService rag, IOptions<AiGovernanceOptions> options)
            : base(llm, rag, options.Value) { }

        public override AgentDescriptor Descriptor
        {
            get
            {
                return new AgentDescriptor
                {
                    Name = "Document Agent",
                    Intent = BusinessIntent.Document,
                    Description = "Extracts, summarizes and interprets enterprise documents with citations.",
                    Capabilities = { "Summarization", "Clause extraction", "Policy Q&A" }
                };
            }
        }

        protected override string SystemPrompt
        {
            get { return "You are a document analyst. Summarize, extract and interpret enterprise documents accurately and concisely."; }
        }

        public override async Task<AgentResult> ExecuteAsync(AgentRequest request, CancellationToken ct = default)
        {
            var citations = await Rag.RetrieveAsync(request.Message, request.Roles, 4, ct);
            var llm = await AskAsync(request, Rag.BuildContextBlock(citations), ct);
            return new AgentResult { AgentName = Descriptor.Name, Answer = llm.Content, Citations = citations.ToListSafe(), TokensUsed = llm.TotalTokens };
        }
    }

    internal static class CitationExtensions
    {
        public static System.Collections.Generic.List<Citation> ToListSafe(this System.Collections.Generic.IReadOnlyList<Citation> items)
        {
            return new System.Collections.Generic.List<Citation>(items);
        }
    }
}
