using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Basket.Sdk.Contracts;

namespace Basket.Sdk;

/// <summary>
/// Typed client for basket-service. Other services (e.g. ordering at checkout) depend on THIS, not on a
/// raw HttpClient or on Basket's Domain/Infrastructure. Registered via <c>AddBasketClient</c>.
/// All basket routes are <c>/me</c> — the caller is the JWT <c>sub</c>, so the calling context's auth
/// header determines whose basket is read/written; there is no userId parameter.
/// </summary>
public sealed class BasketClient(HttpClient http)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task<BasketResponse?> GetMyBasketAsync(CancellationToken ct = default)
    {
        using var response = await http.GetAsync("/baskets/me", ct);
        if (response.StatusCode == HttpStatusCode.NotFound) return null;
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<BasketResponse>(JsonOptions, ct);
    }

    public async Task<BasketResponse?> AddItemAsync(AddItemRequest request, CancellationToken ct = default)
    {
        using var response = await http.PutAsJsonAsync("/baskets/me/items", request, JsonOptions, ct);
        if (response.StatusCode == HttpStatusCode.NotFound) return null;
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<BasketResponse>(JsonOptions, ct);
    }

    public async Task<BasketResponse?> RemoveItemAsync(Guid productId, string size, CancellationToken ct = default)
    {
        using var response = await http.DeleteAsync(
            $"/baskets/me/items/{productId}?size={Uri.EscapeDataString(size)}", ct);
        if (response.StatusCode == HttpStatusCode.NotFound) return null;
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<BasketResponse>(JsonOptions, ct);
    }

    public async Task ClearAsync(CancellationToken ct = default)
    {
        using var response = await http.DeleteAsync("/baskets/me", ct);
        response.EnsureSuccessStatusCode();
    }
}
