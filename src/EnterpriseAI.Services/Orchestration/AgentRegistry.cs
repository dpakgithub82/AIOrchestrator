using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using EnterpriseAI.Contracts.Abstractions;
using EnterpriseAI.Contracts.Models;

namespace EnterpriseAI.Services.Orchestration
{
    /// <summary>Agent registration. Every IAgent registered in DI is picked up automatically; more can be registered at runtime.</summary>
    public class AgentRegistry : IAgentRegistry
    {
        private readonly ConcurrentDictionary<BusinessIntent, IAgent> _agents = new ConcurrentDictionary<BusinessIntent, IAgent>();

        public AgentRegistry(IEnumerable<IAgent> agents)
        {
            foreach (var a in agents) Register(a);
        }

        public void Register(IAgent agent)
        {
            _agents[agent.Descriptor.Intent] = agent;
        }

        public IAgent Resolve(BusinessIntent intent)
        {
            IAgent a;
            return _agents.TryGetValue(intent, out a) ? a : null;
        }

        public IReadOnlyList<AgentDescriptor> List()
        {
            return _agents.Values.Select(a => a.Descriptor).OrderBy(d => d.Name).ToList();
        }
    }
}
