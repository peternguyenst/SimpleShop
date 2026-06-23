using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Shared.Auth;

/// <summary>
/// Maps <see cref="MissingUserIdException"/> (thrown by <see cref="ICurrentUser.GetUserId"/>) to an
/// RFC7807 401 response, so controllers never null-check the user id themselves. Registered for every
/// service by <c>AddPlatformAuth</c>; requires <c>app.UseExceptionHandler()</c> in the pipeline.
/// </summary>
public sealed class MissingUserIdExceptionHandler : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken ct)
    {
        if (exception is not MissingUserIdException) return false;

        httpContext.Response.StatusCode = StatusCodes.Status401Unauthorized;
        await httpContext.Response.WriteAsJsonAsync(new ProblemDetails
        {
            Status = StatusCodes.Status401Unauthorized,
            Title = "Unauthorized.",
            Detail = exception.Message,
        }, ct);

        return true;
    }
}
