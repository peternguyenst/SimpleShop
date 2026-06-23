using System.Security.Claims;
using Microsoft.AspNetCore.Http;

namespace Shared.Auth;

/// <summary>The authenticated caller for the current request (resolved from the validated identity).</summary>
public interface ICurrentUser
{
    /// <summary>The caller's user id (JWT <c>sub</c>), or <c>null</c> when the request is anonymous.</summary>
    string? UserId { get; }

    /// <summary>
    /// The caller's user id, guaranteed non-null. Use this on <c>[Authorize]</c>d endpoints instead of
    /// null-checking <see cref="UserId"/> in every action. Throws <see cref="MissingUserIdException"/>
    /// (mapped to 401 by <c>AddPlatformAuth</c>'s exception handler) when there is no user id.
    /// </summary>
    string GetUserId();

    IReadOnlyCollection<string> Roles { get; }
    bool IsAuthenticated { get; }
    bool IsInRole(string role);
}

internal sealed class CurrentUser(IHttpContextAccessor accessor) : ICurrentUser
{
    private ClaimsPrincipal? Principal => accessor.HttpContext?.User;

    public string? UserId => Principal?.FindFirstValue(ClaimTypes.NameIdentifier);

    public string GetUserId() => UserId ?? throw new MissingUserIdException();

    public IReadOnlyCollection<string> Roles =>
        Principal?.FindAll(ClaimTypes.Role).Select(c => c.Value).ToArray() ?? [];

    public bool IsAuthenticated => Principal?.Identity?.IsAuthenticated ?? false;

    public bool IsInRole(string role) => Principal?.IsInRole(role) ?? false;
}
