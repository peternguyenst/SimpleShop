using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Shared.Auth;

/// <summary>
/// Trusts identity headers injected by the gateway (Kong) AFTER it validated the JWT at the edge.
/// Builds a <see cref="ClaimsPrincipal"/> from <c>X-User-Id</c> / <c>X-User-Roles</c> so standard
/// <c>[Authorize]</c> + role policies work. Services are not publicly reachable, so the headers are trusted.
/// </summary>
internal sealed class GatewayHeaderAuthenticationHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var userId = Request.Headers[PlatformAuth.UserIdHeader].ToString();
        if (string.IsNullOrWhiteSpace(userId))
            return Task.FromResult(AuthenticateResult.NoResult()); // anonymous — public endpoints still work

        var claims = new List<Claim> { new(ClaimTypes.NameIdentifier, userId) };

        var roles = Request.Headers[PlatformAuth.RolesHeader].ToString();
        if (!string.IsNullOrWhiteSpace(roles))
            claims.AddRange(roles
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(r => new Claim(ClaimTypes.Role, r)));

        var identity = new ClaimsIdentity(claims, PlatformAuth.Scheme, ClaimTypes.NameIdentifier, ClaimTypes.Role);
        var ticket = new AuthenticationTicket(new ClaimsPrincipal(identity), PlatformAuth.Scheme);
        return Task.FromResult(AuthenticateResult.Success(ticket));
    }
}
