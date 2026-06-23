using System.Net;
using System.Net.Http.Json;
using Inventory.IntegrationTests.Infrastructure;

namespace Inventory.IntegrationTests;

/// <summary>
/// Controller-level integration tests: real HTTP pipeline (Inventory.Api) over a real Postgres
/// (Testcontainers), auth faked via <see cref="TestAuthHandler"/>. We never touch repositories directly.
/// </summary>
public sealed class InventoryEndpointTests(InventoryApiFixture fixture) : IClassFixture<InventoryApiFixture>
{
    private HttpClient NewClient() => fixture.Factory.CreateClient();

    public record StockLevelView(string Size, int Available);
    public record InventoryView(Guid ProductId, StockLevelView[] Stocks);

    private static object Adjust(string size, int delta) => new { size, delta };

    [Fact]
    public async Task Get_unknown_product_returns_404()
    {
        var client = NewClient();
        var resp = await client.GetAsync($"/inventory/{Guid.NewGuid()}");
        Assert.Equal(HttpStatusCode.NotFound, resp.StatusCode);
    }

    [Fact]
    public async Task Adjust_requires_authentication()
    {
        var client = NewClient().Anonymous();
        var resp = await client.PostAsJsonAsync($"/inventory/{Guid.NewGuid()}/adjust", Adjust("M", 5));
        Assert.Equal(HttpStatusCode.Unauthorized, resp.StatusCode);
    }

    [Fact]
    public async Task Adjust_requires_admin_role()
    {
        var client = NewClient().AsUser();
        var resp = await client.PostAsJsonAsync($"/inventory/{Guid.NewGuid()}/adjust", Adjust("M", 5));
        Assert.Equal(HttpStatusCode.Forbidden, resp.StatusCode);
    }

    [Fact]
    public async Task Admin_can_adjust_then_read_back()
    {
        var client = NewClient().AsAdmin();
        var productId = Guid.NewGuid();

        var adjust = await client.PostAsJsonAsync($"/inventory/{productId}/adjust", Adjust("M", 12));
        Assert.Equal(HttpStatusCode.OK, adjust.StatusCode);

        var view = await client.AsAdmin().GetFromJsonAsync<InventoryView>($"/inventory/{productId}");
        Assert.NotNull(view);
        Assert.Contains(view!.Stocks, s => s.Size == "M" && s.Available == 12);
    }

    [Fact]
    public async Task Admin_adjust_invalid_body_returns_400()
    {
        var client = NewClient().AsAdmin();
        var resp = await client.PostAsJsonAsync($"/inventory/{Guid.NewGuid()}/adjust", Adjust("M", 0));
        Assert.Equal(HttpStatusCode.BadRequest, resp.StatusCode);
    }

    [Fact]
    public async Task List_by_product_ids_returns_known_products()
    {
        var client = NewClient().AsAdmin();
        var p1 = Guid.NewGuid();
        var p2 = Guid.NewGuid();
        await client.PostAsJsonAsync($"/inventory/{p1}/adjust", Adjust("S", 3));
        await client.PostAsJsonAsync($"/inventory/{p2}/adjust", Adjust("L", 4));

        var list = await client.GetFromJsonAsync<List<InventoryView>>($"/inventory?productIds={p1},{p2}");

        Assert.NotNull(list);
        Assert.Contains(list!, i => i.ProductId == p1);
        Assert.Contains(list!, i => i.ProductId == p2);
    }
}
