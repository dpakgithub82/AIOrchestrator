using EnterpriseAI.Contracts.Abstractions;
using EnterpriseAI.Contracts.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EnterpriseAI.Api.Controllers;

[ApiController]
[Route("api/agents")]
[Authorize(Policy = "AiUser")]
public class AgentsController : ControllerBase
{
    private readonly IAgentRegistry _registry;
    public AgentsController(IAgentRegistry registry) => _registry = registry;

    /// <summary>Lists registered agents and their capabilities.</summary>
    [HttpGet]
    public ActionResult<IReadOnlyList<AgentDescriptor>> List() => Ok(_registry.List());
}
