using Microsoft.AspNetCore.Mvc;

namespace EnterpriseAI.Api.Middleware;

/// <summary>Maps domain exceptions to ProblemDetails so AI/provider failures never leak internals.</summary>
public class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _log;

    public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> log)
    {
        _next = next;
        _log = log;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            var (status, title) = ex switch
            {
                KeyNotFoundException => (StatusCodes.Status404NotFound, "Not found"),
                InvalidOperationException => (StatusCodes.Status409Conflict, "Invalid operation"),
                HttpRequestException => (StatusCodes.Status502BadGateway, "AI provider unavailable"),
                _ => (StatusCodes.Status500InternalServerError, "Unexpected error")
            };

            _log.LogError(ex, "Unhandled exception ({Status})", status);
            context.Response.StatusCode = status;
            context.Response.ContentType = "application/problem+json";
            await context.Response.WriteAsJsonAsync(new ProblemDetails
            {
                Status = status,
                Title = title,
                Detail = status == 500 ? "An unexpected error occurred." : ex.Message
            });
        }
    }
}
