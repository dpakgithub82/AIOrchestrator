using EnterpriseAI.Contracts.Abstractions;
using EnterpriseAI.Services.Agents;
using EnterpriseAI.Services.Governance;
using EnterpriseAI.Services.Llm;
using EnterpriseAI.Services.Messaging;
using EnterpriseAI.Services.Options;
using EnterpriseAI.Services.Orchestration;
using EnterpriseAI.Services.Rag;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace EnterpriseAI.Services.DependencyInjection
{
    public static class ServiceCollectionExtensions
    {
        /// <summary>Registers the whole AI Enablement Layer. Repositories are registered separately (AddEnterpriseRepositories).</summary>
        public static IServiceCollection AddAiEnablementServices(this IServiceCollection services, IConfiguration config)
        {
            services.Configure<AiGovernanceOptions>(config.GetSection(AiGovernanceOptions.Section));
            services.Configure<AzureOpenAiOptions>(config.GetSection(AzureOpenAiOptions.Section));
            services.Configure<AzureSearchOptions>(config.GetSection(AzureSearchOptions.Section));
            services.Configure<ServiceBusOptions>(config.GetSection(ServiceBusOptions.Section));

            var governance = config.GetSection(AiGovernanceOptions.Section).Get<AiGovernanceOptions>() ?? new AiGovernanceOptions();
            var serviceBusConn = config[ServiceBusOptions.Section + ":ConnectionString"];

            // ---- Model + retrieval providers (Azure vs offline mock) ----
            if (governance.UseMockAi)
            {
                services.AddSingleton<ILlmClient, MockLlmClient>();
                services.AddSingleton<IEmbeddingClient, HashingEmbeddingClient>();
                services.AddSingleton<IVectorSearchClient, InMemoryVectorSearchClient>();
            }
            else
            {
                services.AddHttpClient<ILlmClient, AzureOpenAiClient>();
                services.AddHttpClient<IEmbeddingClient, AzureOpenAiEmbeddingClient>();
                services.AddHttpClient<IVectorSearchClient, AzureAiSearchClient>();
            }

            // ---- Messaging ----
            if (string.IsNullOrWhiteSpace(serviceBusConn)) services.AddSingleton<IMessageBus, InMemoryMessageBus>();
            else services.AddSingleton<IMessageBus, ServiceBusMessageBus>();

            // ---- RAG + governance ----
            services.AddSingleton<IRagService, RagService>();
            services.AddSingleton<RagIndexInitializer>();
            services.AddSingleton<IPromptGuard, PromptGuard>();
            services.AddSingleton<IResponseValidator, ResponseValidator>();
            services.AddSingleton<ITokenBudgetService, TokenBudgetService>();
            services.AddSingleton<IApprovalService, ApprovalService>();
            services.AddSingleton<IAuditTrailService, AuditTrailService>();

            // ---- Agents: add a new IAgent here and the registry discovers it automatically ----
            services.AddSingleton<IAgent, AuditAgent>();
            services.AddSingleton<IAgent, DocumentAgent>();
            services.AddSingleton<IAgent, ReportingAgent>();
            services.AddSingleton<IAgent, WorkflowAgent>();
            services.AddSingleton<IAgentRegistry, AgentRegistry>();

            // ---- Orchestration ----
            services.AddSingleton<IIntentClassifier, IntentClassifier>();
            services.AddSingleton<IAiOrchestrator, AiOrchestrator>();

            return services;
        }
    }
}
