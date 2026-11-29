using EnterpriseAI.Contracts.Abstractions;
using EnterpriseAI.Repositories.InMemory;
using Microsoft.Extensions.DependencyInjection;

namespace EnterpriseAI.Repositories
{
    public static class RepositoryServiceCollectionExtensions
    {
        /// <summary>Registers the repository layer. Singleton because the demo stores are in-memory;
        /// use Scoped for DbContext/Dapper based implementations.</summary>
        public static IServiceCollection AddEnterpriseRepositories(this IServiceCollection services)
        {
            services.AddSingleton<IConversationRepository, InMemoryConversationRepository>();
            services.AddSingleton<IAuditFindingRepository, InMemoryAuditFindingRepository>();
            services.AddSingleton<IDocumentRepository, InMemoryDocumentRepository>();
            services.AddSingleton<IApprovalRepository, InMemoryApprovalRepository>();
            services.AddSingleton<IAuditTrailRepository, InMemoryAuditTrailRepository>();
            services.AddSingleton<IWorkflowTaskRepository, InMemoryWorkflowTaskRepository>();
            return services;
        }
    }
}
