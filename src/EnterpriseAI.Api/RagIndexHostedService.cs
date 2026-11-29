using EnterpriseAI.Contracts.Abstractions;

namespace EnterpriseAI.Api;

/// <summary>Builds the retrieval index at startup. In production run this as a scheduled indexer / Service Bus triggered job.</summary>
public class RagIndexHostedService : IHostedService
{
    private readonly IRagService _rag;
    private readonly ILogger<RagIndexHostedService> _log;

    public RagIndexHostedService(IRagService rag, ILogger<RagIndexHostedService> log)
    {
        _rag = rag;
        _log = log;
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        try
        {
            await _rag.ReindexAsync(cancellationToken);
            _log.LogInformation("RAG index built.");
        }
        catch (Exception ex)
        {
            // Do not block startup if the search service is temporarily unavailable.
            _log.LogError(ex, "RAG index build failed.");
        }
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
