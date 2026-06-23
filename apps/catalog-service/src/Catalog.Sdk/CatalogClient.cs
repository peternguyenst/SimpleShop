using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Catalog.Sdk.Contracts;

namespace Catalog.Sdk;

/// <summary>
/// Typed client for catalog-service. Other services depend on THIS, not on a raw HttpClient
/// or on Catalog's Domain/Infrastructure. Registered via <c>AddCatalogClient</c>.
/// </summary>
public sealed class CatalogClient(HttpClient http)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task<ProductResponse?> GetProductAsync(Guid id, CancellationToken ct = default)
    {
        using var response = await http.GetAsync($"/products/{id}", ct);
        if (response.StatusCode == HttpStatusCode.NotFound) return null;
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<ProductResponse>(JsonOptions, ct);
    }

    public async Task<IReadOnlyList<ProductResponse>> ListProductsAsync(
        string? category = null, int page = 1, int pageSize = 20, CancellationToken ct = default)
    {
        var url = $"/products?page={page}&pageSize={pageSize}";
        if (!string.IsNullOrWhiteSpace(category)) url += $"&category={Uri.EscapeDataString(category)}";

        var result = await http.GetFromJsonAsync<List<ProductResponse>>(url, JsonOptions, ct);
        return result ?? [];
    }
}
