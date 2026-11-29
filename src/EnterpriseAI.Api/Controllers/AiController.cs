using System.ComponentModel.DataAnnotations;
using EnterpriseAI.Contracts.Abstractions;
using EnterpriseAI.Contracts.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EnterpriseAI.Api.Controllers;

public class ChatInput
{
    [Required, StringLength(4000, MinimumLength = 1)]
    public string Message { get; set; } = string.Empty;
    public string? ConversationId { get; set; }
}

/// <summary>Single AI entry point that existing React/Angular apps and legacy systems call through the API gateway.</summary>
[ApiController]
[Route("api/ai")]
[Authorize(Policy = "AiUser")]
public class AiController : ControllerBase
{
    private readonly IAiOrchestrator _orchestrator;
    private readonly IUserContext _user;

    public AiController(IAiOrchestrator orchestrator, IUserContext user)
    {
        _orchestrator = orchestrator;
        _user = user;
    }

    /// <summary>Send a natural-language request. The orchestrator detects intent and routes to the right agent.</summary>
    [HttpPost("chat")]
    [ProducesResponseType(typeof(ChatResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<ChatResponse>> Chat([FromBody] ChatInput input, CancellationToken ct)
    {
        var response = await _orchestrator.HandleAsync(new ChatRequest
        {
            UserId = _user.UserId,
            Roles = _user.Roles.ToList(),
            ConversationId = input.ConversationId ?? string.Empty,
            Message = input.Message
        }, ct);

        return Ok(response);
    }
}
