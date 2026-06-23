using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.DependencyInjection;

namespace Shared.Auth;

public static class DependencyInjection
{
    /// <summary>
    /// Registers gateway-header authentication (trusts the Kong-injected <c>X-User-*</c> headers set after
    /// edge JWT validation), <see cref="ICurrentUser"/>, an <c>Admin</c> authorization policy, and the
    /// <see cref="MissingUserIdExceptionHandler"/> (maps <see cref="MissingUserIdException"/> → 401).
    /// Call <c>app.UseAuthentication()</c> + <c>app.UseAuthorization()</c> + <c>app.UseExceptionHandler()</c>
    /// in the pipeline.
    /// </summary>
    public static IServiceCollection AddPlatformAuth(this IServiceCollection services)
    {
        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentUser, CurrentUser>();
        services.AddExceptionHandler<MissingUserIdExceptionHandler>();

        services.AddAuthentication(PlatformAuth.Scheme)
            .AddScheme<AuthenticationSchemeOptions, GatewayHeaderAuthenticationHandler>(PlatformAuth.Scheme, null);

        services.AddAuthorization(options =>
            options.AddPolicy(PlatformAuth.AdminPolicy, p => p.RequireRole(PlatformAuth.AdminRole)));

        return services;
    }
}
