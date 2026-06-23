namespace Shared.Auth;

/// <summary>Names shared by the gateway-header auth scheme. Kong injects these after validating the JWT.</summary>
public static class PlatformAuth
{
    public const string Scheme = "GatewayHeaders";

    /// <summary>Caller's user id (JWT `sub`), injected by Kong after edge validation.</summary>
    public const string UserIdHeader = "X-User-Id";

    /// <summary>Comma-separated realm roles, injected by Kong.</summary>
    public const string RolesHeader = "X-User-Roles";

    public const string AdminPolicy = "Admin";
    public const string AdminRole = "admin";
}
