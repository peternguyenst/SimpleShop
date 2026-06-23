using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Shared.Kernel;

namespace Shared.Telemetry;

/// <summary>
/// Maps domain exceptions to RFC7807 responses — <see cref="NotFoundException"/> → 404,
/// <see cref="ConflictException"/> → 409 — so services don't hand-roll try/catch in controllers.
/// Register with <c>AddExceptionHandler&lt;DomainExceptionHandler&gt;()</c> alongside <see cref="ValidationExceptionHandler"/>.
/// </summary>
public sealed class DomainExceptionHandler : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken ct)
    {
        var (status, title) = exception switch
        {
            NotFoundException => (StatusCodes.Status404NotFound, "Resource not found."),
            ConflictException => (StatusCodes.Status409Conflict, "Request conflicts with the current state."),
            _ => (0, string.Empty),
        };
        if (status == 0) return false;

        httpContext.Response.StatusCode = status;
        await httpContext.Response.WriteAsJsonAsync(new ProblemDetails
        {
            Status = status,
            Title = title,
            Detail = exception.Message,
        }, ct);

        return true;
    }
}
