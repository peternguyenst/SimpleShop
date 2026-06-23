using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Ordering.Sdk.Contracts;

namespace Ordering.Sdk;

/// <summary>
/// Typed client for ordering-service. Other services depend on THIS, not on a raw HttpClient
/// or on Ordering's Domain/Infrastructure. Registered via <c>AddOrderingClient</c>.
/// </summary>
public sealed class OrderingClient(HttpClient http)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task<OrderResponse?> GetOrderAsync(Guid id, CancellationToken ct = default)
    {
        using var response = await http.GetAsync($"/orders/{id}", ct);
        if (response.StatusCode == HttpStatusCode.NotFound) return null;
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<OrderResponse>(JsonOptions, ct);
    }

    public async Task<IReadOnlyList<OrderResponse>> ListOrdersAsync(CancellationToken ct = default)
    {
        var result = await http.GetFromJsonAsync<List<OrderResponse>>("/orders", JsonOptions, ct);
        return result ?? [];
    }

    public async Task<OrderResponse?> PlaceOrderAsync(CancellationToken ct = default)
    {
        // Checkout takes no body — the user is the token's sub, the basket is fetched server-side.
        using var response = await http.PostAsync("/orders", content: null, ct);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<OrderResponse>(JsonOptions, ct);
    }
}
