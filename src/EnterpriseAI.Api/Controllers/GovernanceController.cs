using EnterpriseAI.Contracts.Abstractions;
using EnterpriseAI.Contracts.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EnterpriseAI.Api.Controllers;

/// <summary>Responsible-AI auditability: who asked what, which agent answered, tokens used, outcome.</summary>
[ApiController]
[Route("api/governance")]
[Authorize(Policy = "Admin")]
public class GovernanceController : ControllerBase
{
    private readonly IAuditTrailService _trail;
    private readonly ITokenBudgetService _budget;
    private readonly IUserContext _user;

    public GovernanceController(IAuditTrailService trail, ITokenBudgetService budget, IUserContext user)
    {
        _trail = trail;
        _budget = budget;
        _user = user;
    }

    [HttpGet("audit-trail")]
    public async Task<ActionResult<IReadOnlyList<AuditTrailEntry>>> AuditTrail([FromQuery] int count = 50, CancellationToken ct = default)
        => Ok(await _trail.GetRecentAsync(Math.Clamp(count, 1, 500), ct));

    [HttpGet("token-usage")]
    public ActionResult<object> TokenUsage() => Ok(new { userId = _user.UserId, tokensUsedToday = _budget.GetUsedToday(_user.UserId) });
}
