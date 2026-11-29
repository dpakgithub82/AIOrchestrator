using System;
using System.Collections.Concurrent;
using EnterpriseAI.Contracts.Abstractions;
using EnterpriseAI.Services.Options;
using Microsoft.Extensions.Options;

namespace EnterpriseAI.Services.Governance
{
    /// <summary>Per-user daily token budget (cost control). Use Redis/SQL for multi-instance deployments.</summary>
    public class TokenBudgetService : ITokenBudgetService
    {
        private readonly AiGovernanceOptions _opt;
        private readonly ConcurrentDictionary<string, int> _usage = new ConcurrentDictionary<string, int>();

        public TokenBudgetService(IOptions<AiGovernanceOptions> options) { _opt = options.Value; }

        private static string Key(string userId) { return userId + "|" + DateTime.UtcNow.ToString("yyyyMMdd"); }

        public bool TryConsume(string userId, int tokens)
        {
            var key = Key(userId);
            var used = _usage.GetOrAdd(key, 0);
            if (used >= _opt.DailyTokenBudgetPerUser) return false;
            _usage.AddOrUpdate(key, tokens, (k, v) => v + tokens);
            return true;
        }

        public int GetUsedToday(string userId)
        {
            int v;
            return _usage.TryGetValue(Key(userId), out v) ? v : 0;
        }
    }
}
