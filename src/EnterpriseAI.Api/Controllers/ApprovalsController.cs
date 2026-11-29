using EnterpriseAI.Contracts.Abstractions;
using EnterpriseAI.Contracts.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EnterpriseAI.Api.Controllers;

public class ApprovalDecisionInput
{
    public bool Approve { get; set; }
    public string? Comment { get; set; }
}

/// <summary>Human-in-the-loop approvals for actions proposed by AI agents.</summary>
[ApiController]
[Route("api/approvals")]
public class ApprovalsController : ControllerBase
{
    private readonly IApprovalService _approvals;
    private readonly IUserContext _user;

    public ApprovalsController(IApprovalService approvals, IUserContext user)
    {
        _approvals = approvals;
        _user = user;
    }

    [HttpGet]
    [Authorize(Policy = "Approver")]
    public async Task<ActionResult<IReadOnlyList<ApprovalRequest>>> List([FromQuery] ApprovalStatus? status, CancellationToken ct)
        => Ok(await _approvals.ListAsync(status, ct));

    [HttpGet("{id}")]
    [Authorize(Policy = "Approver")]
    public async Task<ActionResult<ApprovalRequest>> Get(string id, CancellationToken ct)
    {
        var item = await _approvals.GetAsync(id, ct);
        return item is null ? NotFound() : Ok(item);
    }

    [HttpPost("{id}/decision")]
    [Authorize(Policy = "Approver")]
    public async Task<ActionResult<ApprovalRequest>> Decide(string id, [FromBody] ApprovalDecisionInput input, CancellationToken ct)
        => Ok(await _approvals.DecideAsync(id, _user.UserId, input.Approve, input.Comment ?? string.Empty, ct));
}
