using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Inventory.Sdk.Contracts;

namespace Inventory.Sdk;

/// <summary>
/// Typed client for inventory-service. Other services depend on THIS, not on a raw HttpClient
/// or on Inventory's Domain/Infrastructure. Registered via <c>AddInventoryClient</c>.
/// </summary>
public sealed class InventoryClient(HttpClient http)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task<InventoryResponse?> GetInventoryAsync(Guid productId, CancellationToken ct = default)
    {
        using var response = await http.GetAsync($"/inventory/{productId}", ct);
        if (response.StatusCode == HttpStatusCode.NotFound) return null;
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<InventoryResponse>(JsonOptions, ct);
    }

    public async Task<IReadOnlyList<InventoryResponse>> ListInventoryAsync(
        IEnumerable<Guid> productIds, CancellationToken ct = default)
    {
        var ids = string.Join(',', productIds);
        var url = $"/inventory?productIds={Uri.EscapeDataString(ids)}";
        var result = await http.GetFromJsonAsync<List<InventoryResponse>>(url, JsonOptions, ct);
        return result ?? [];
    }

    public async Task<InventoryResponse?> AdjustStockAsync(
        Guid productId, AdjustStockRequest request, CancellationToken ct = default)
    {
        using var response = await http.PostAsJsonAsync($"/inventory/{productId}/adjust", request, JsonOptions, ct);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<InventoryResponse>(JsonOptions, ct);
    }
}
