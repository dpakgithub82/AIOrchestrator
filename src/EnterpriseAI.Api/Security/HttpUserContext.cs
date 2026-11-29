using System.Security.Claims;
using EnterpriseAI.Contracts.Abstractions;

namespace EnterpriseAI.Api.Security;

/// <summary>
/// Resolves the caller from the Entra ID token. When authentication is disabled (local dev only)
/// the identity comes from the X-User-Id / X-User-Roles headers.
/// </summary>
public class HttpUserContext : IUserContext
{
    public string UserId { get; }
    public IReadOnlyList<string> Roles { get; }

    public HttpUserContext(IHttpContextAccessor accessor)
    {
        var http = accessor.HttpContext;
        var user = http?.User;

        if (user?.Identity?.IsAuthenticated == true)
        {
            UserId = user.FindFirst("oid")?.Value ?? user.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? user.Identity!.Name ?? "unknown";
            Roles = user.FindAll(ClaimTypes.Role).Concat(user.FindAll("roles"))
                        .Select(c => c.Value).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        }
        else
        {
            UserId = http?.Request.Headers["X-User-Id"].FirstOrDefault() ?? "dev-user";
            var roles = http?.Request.Headers["X-User-Roles"].FirstOrDefault() ?? "Auditor,Analyst,Approver,Admin";
            Roles = roles.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();
        }
    }
}
