using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace Shared.Auth;

/// <summary>
/// Forwards the caller's <c>Authorization</c> header onto outgoing service-to-service HTTP calls, so a
/// typed SDK client (e.g. ordering → basket) acts as the authenticated user. Without this, calling another
/// service's authenticated endpoint (like basket's <c>/baskets/me</c>) returns 401.
/// </summary>
public sealed class BearerTokenForwardingHandler(IHttpContextAccessor accessor) : DelegatingHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var authorization = accessor.HttpContext?.Request.Headers.Authorization.ToString();
        if (!string.IsNullOrWhiteSpace(authorization) && request.Headers.Authorization is null)
            request.Headers.TryAddWithoutValidation("Authorization", authorization);

        return base.SendAsync(request, cancellationToken);
    }
}

public static class BearerForwardingExtensions
{
    /// <summary>
    /// Attaches <see cref="BearerTokenForwardingHandler"/> to a typed-client pipeline so it forwards the
    /// caller's bearer token (service-to-service "act as the user"). <c>IHttpContextAccessor</c> is registered
    /// by <c>AddPlatformAuth</c>.
    /// </summary>
    public static IHttpClientBuilder AddBearerForwarding(this IHttpClientBuilder builder)
    {
        builder.Services.AddHttpContextAccessor();
        builder.Services.AddTransient<BearerTokenForwardingHandler>();
        return builder.AddHttpMessageHandler<BearerTokenForwardingHandler>();
    }
}
