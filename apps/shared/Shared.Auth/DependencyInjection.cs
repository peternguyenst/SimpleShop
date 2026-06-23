using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;

namespace Shared.Auth;

public static class DependencyInjection
{
    /// <summary>
    /// Registers platform auth. When <c>Keycloak:Authority</c> is configured, the service validates the
    /// realm's JWT in-process (ASP.NET <c>JwtBearer</c>) — mapping <c>sub</c> → NameIdentifier and Keycloak's
    /// <c>realm_access.roles</c> → role claims so <c>[Authorize(Policy=Admin)]</c> works. Without an authority
    /// it falls back to the gateway-header scheme (which the integration tests override). Also registers
    /// <see cref="ICurrentUser"/>, the <c>Admin</c> policy, and the 401 handler for <see cref="MissingUserIdException"/>.
    /// Call <c>UseAuthentication()</c> + <c>UseAuthorization()</c> + <c>UseExceptionHandler()</c> in the pipeline.
    /// </summary>
    public static IServiceCollection AddPlatformAuth(this IServiceCollection services, IConfiguration config)
    {
        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentUser, CurrentUser>();
        services.AddExceptionHandler<MissingUserIdExceptionHandler>();

        var authority = config["Keycloak:Authority"];
        var useJwt = !string.IsNullOrWhiteSpace(authority);
        var defaultScheme = useJwt ? JwtBearerDefaults.AuthenticationScheme : PlatformAuth.Scheme;

        var auth = services.AddAuthentication(options =>
        {
            options.DefaultAuthenticateScheme = defaultScheme;
            options.DefaultChallengeScheme = defaultScheme;
            options.DefaultScheme = defaultScheme;
        });

        // Gateway-header scheme is always registered (integration tests override the default to a Test scheme).
        auth.AddScheme<AuthenticationSchemeOptions, GatewayHeaderAuthenticationHandler>(PlatformAuth.Scheme, null);

        if (useJwt)
        {
            // Keys are fetched from the OIDC metadata (in-cluster authority); ValidIssuers covers the in-cluster
            // and external (browser) issuer so a token works whichever host minted it.
            var validIssuers = (config["Keycloak:ValidIssuers"] ?? authority!)
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

            auth.AddJwtBearer(options =>
            {
                options.Authority = authority;
                var metadata = config["Keycloak:MetadataAddress"];
                if (!string.IsNullOrWhiteSpace(metadata)) options.MetadataAddress = metadata;
                options.RequireHttpsMetadata = false; // lab: Keycloak over HTTP
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuers = validIssuers,
                    ValidateAudience = false, // Keycloak access-token aud is "account"; authz is via roles, not aud
                    ValidateLifetime = true,
                    RoleClaimType = ClaimTypes.Role,
                };
                options.Events = new JwtBearerEvents
                {
                    OnTokenValidated = ctx =>
                    {
                        if (ctx.Principal?.Identity is not ClaimsIdentity identity)
                            return Task.CompletedTask;

                        // sub -> NameIdentifier (so ICurrentUser.UserId resolves regardless of inbound mapping)
                        var sub = ctx.Principal.FindFirst("sub")?.Value;
                        if (!string.IsNullOrEmpty(sub) && identity.FindFirst(ClaimTypes.NameIdentifier) is null)
                            identity.AddClaim(new Claim(ClaimTypes.NameIdentifier, sub));

                        // Keycloak realm roles (realm_access.roles) -> role claims
                        var realmAccess = ctx.Principal.FindFirst("realm_access")?.Value;
                        if (!string.IsNullOrEmpty(realmAccess))
                        {
                            using var doc = JsonDocument.Parse(realmAccess);
                            if (doc.RootElement.TryGetProperty("roles", out var roles) && roles.ValueKind == JsonValueKind.Array)
                                foreach (var role in roles.EnumerateArray())
                                    if (role.GetString() is { } name)
                                        identity.AddClaim(new Claim(ClaimTypes.Role, name));
                        }

                        return Task.CompletedTask;
                    }
                };
            });
        }

        services.AddAuthorization(options =>
            options.AddPolicy(PlatformAuth.AdminPolicy, p => p.RequireRole(PlatformAuth.AdminRole)));

        return services;
    }
}
