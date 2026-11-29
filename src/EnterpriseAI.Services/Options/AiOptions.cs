namespace EnterpriseAI.Services.Options
{
    public class AzureOpenAiOptions
    {
        public const string Section = "AzureOpenAI";
        public string Endpoint { get; set; }                 // https://my-resource.openai.azure.com
        public string ApiKey { get; set; }                   // store in Key Vault
        public string ChatDeployment { get; set; } = "gpt-4o";
        public string EmbeddingDeployment { get; set; } = "text-embedding-3-small";
        public string ApiVersion { get; set; } = "2024-06-01";
    }

    public class AzureSearchOptions
    {
        public const string Section = "AzureAISearch";
        public string Endpoint { get; set; }                 // https://my-search.search.windows.net
        public string ApiKey { get; set; }
        public string IndexName { get; set; } = "enterprise-docs";
        public string SemanticConfiguration { get; set; } = "default";
        public string ApiVersion { get; set; } = "2024-07-01";
    }

    public class ServiceBusOptions
    {
        public const string Section = "ServiceBus";
        public string ConnectionString { get; set; }
    }

    public class AiGovernanceOptions
    {
        public const string Section = "AiGovernance";
        /// <summary>true = deterministic offline mocks (no Azure needed). false = Azure OpenAI + Azure AI Search.</summary>
        public bool UseMockAi { get; set; } = true;
        public int MaxInputChars { get; set; } = 4000;
        public int DailyTokenBudgetPerUser { get; set; } = 50000;
        public int MaxTokensPerResponse { get; set; } = 800;
        public int MaxHistoryTurns { get; set; } = 6;
        public bool RequireApprovalForActions { get; set; } = true;
    }
}
