using System.Net;
using System.Net.Http.Json;
using Basket.IntegrationTests.Infrastructure;

namespace Basket.IntegrationTests;

/// <summary>
/// Controller-level integration tests: real HTTP pipeline (Basket.Api) over a real Redis
/// (Testcontainers), auth faked via <see cref="TestAuthHandler"/> and catalog faked via
/// <see cref="StubCatalogGateway"/>. We never touch the repository directly.
/// </summary>
public sealed class BasketsEndpointTests(BasketApiFixture fixture) : IClassFixture<BasketApiFixture>
{
    private HttpClient NewClient() => fixture.Factory.CreateClient();

    private record BasketView(string UserId, BasketItemView[] Items, decimal Total);
    private record BasketItemView(
        Guid ProductId, string ProductName, string Size, decimal UnitPrice, string Currency, int Quantity, decimal LineTotal);

    private static object AddItemBody(Guid productId, string size = "M", int quantity = 1) =>
        new { productId, size, quantity };

    [Fact]
    public async Task Get_requires_authentication()
    {
        var client = NewClient().Anonymous();

        var resp = await client.GetAsync("/baskets/me");

        Assert.Equal(HttpStatusCode.Unauthorized, resp.StatusCode);
    }

    [Fact]
    public async Task Get_returns_empty_basket_for_new_user()
    {
        var client = NewClient().AsUser("get-empty");

        var basket = await client.GetFromJsonAsync<BasketView>("/baskets/me");

        Assert.NotNull(basket);
        Assert.Equal("get-empty", basket!.UserId);
        Assert.Empty(basket.Items);
        Assert.Equal(0m, basket.Total);
    }

    [Fact]
    public async Task Add_known_product_then_read_back()
    {
        var client = NewClient().AsUser("adder");

        var put = await client.PutAsJsonAsync("/baskets/me/items", AddItemBody(StubCatalogGateway.KnownProductId, "M", 2));
        Assert.Equal(HttpStatusCode.OK, put.StatusCode);

        var basket = await put.Content.ReadFromJsonAsync<BasketView>();
        var line = Assert.Single(basket!.Items);
        Assert.Equal(StubCatalogGateway.KnownProductId, line.ProductId);
        Assert.Equal("Classic Cotton Tee", line.ProductName);
        Assert.Equal(19.90m, line.UnitPrice);
        Assert.Equal(2, line.Quantity);
        Assert.Equal(39.80m, basket.Total);

        // Persisted in Redis: a fresh GET for the same user sees it.
        var reread = await client.GetFromJsonAsync<BasketView>("/baskets/me");
        Assert.Single(reread!.Items);
    }

    [Fact]
    public async Task Add_unknown_product_returns_404()
    {
        var client = NewClient().AsUser("unknown-adder");

        var put = await client.PutAsJsonAsync("/baskets/me/items", AddItemBody(Guid.NewGuid()));

        Assert.Equal(HttpStatusCode.NotFound, put.StatusCode);
    }

    [Fact]
    public async Task Add_invalid_body_returns_400()
    {
        var client = NewClient().AsUser("bad-adder");

        var put = await client.PutAsJsonAsync("/baskets/me/items",
            new { productId = StubCatalogGateway.KnownProductId, size = "", quantity = 0 });

        Assert.Equal(HttpStatusCode.BadRequest, put.StatusCode);
    }

    [Fact]
    public async Task Remove_missing_line_returns_404()
    {
        var client = NewClient().AsUser("remover-empty");

        var resp = await client.DeleteAsync($"/baskets/me/items/{StubCatalogGateway.KnownProductId}?size=M");

        Assert.Equal(HttpStatusCode.NotFound, resp.StatusCode);
    }

    [Fact]
    public async Task Remove_existing_line_returns_updated_basket()
    {
        var client = NewClient().AsUser("remover");
        await client.PutAsJsonAsync("/baskets/me/items", AddItemBody(StubCatalogGateway.KnownProductId, "M", 1));

        var resp = await client.DeleteAsync($"/baskets/me/items/{StubCatalogGateway.KnownProductId}?size=M");
        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);

        var basket = await resp.Content.ReadFromJsonAsync<BasketView>();
        Assert.Empty(basket!.Items);
    }

    [Fact]
    public async Task Clear_returns_204_and_empties_basket()
    {
        var client = NewClient().AsUser("clearer");
        await client.PutAsJsonAsync("/baskets/me/items", AddItemBody(StubCatalogGateway.KnownProductId, "M", 1));

        var clear = await client.DeleteAsync("/baskets/me");
        Assert.Equal(HttpStatusCode.NoContent, clear.StatusCode);

        var basket = await client.GetFromJsonAsync<BasketView>("/baskets/me");
        Assert.Empty(basket!.Items);
    }
}
