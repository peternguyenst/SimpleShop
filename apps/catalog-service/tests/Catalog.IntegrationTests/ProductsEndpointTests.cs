using System.Net;
using System.Net.Http.Json;
using Catalog.IntegrationTests.Infrastructure;

namespace Catalog.IntegrationTests;

/// <summary>
/// Controller-level integration tests: real HTTP pipeline (Catalog.Api) over a real Postgres
/// (Testcontainers), auth faked via <see cref="TestAuthHandler"/>. We never touch repositories directly.
/// </summary>
public sealed class ProductsEndpointTests(CatalogApiFixture fixture) : IClassFixture<CatalogApiFixture>
{
    private HttpClient NewClient() => fixture.Factory.CreateClient();

    public record ProductView(
        Guid Id, string Name, string Description, string Category, decimal Price, string Currency, string[] Sizes);

    private record CreatedResponse(Guid Id);

    private static object SampleProduct(string name = "Test Jacket") => new
    {
        name,
        description = "Integration-test product",
        category = "Outerwear",
        price = 99.00m,
        currency = "USD",
        sizes = new[] { "M", "L" },
    };

    [Fact]
    public async Task List_returns_seeded_products()
    {
        var client = NewClient();

        var products = await client.GetFromJsonAsync<List<ProductView>>("/products");

        Assert.NotNull(products);
        Assert.NotEmpty(products!);
    }

    [Fact]
    public async Task Get_by_id_returns_product_or_404()
    {
        var client = NewClient();
        var products = await client.GetFromJsonAsync<List<ProductView>>("/products");
        var seeded = products!.First();

        var found = await client.GetAsync($"/products/{seeded.Id}");
        Assert.Equal(HttpStatusCode.OK, found.StatusCode);
        var dto = await found.Content.ReadFromJsonAsync<ProductView>();
        Assert.Equal(seeded.Id, dto!.Id);

        var missing = await client.GetAsync($"/products/{Guid.NewGuid()}");
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
    }

    [Fact]
    public async Task Post_requires_authentication()
    {
        var client = NewClient().Anonymous();

        var resp = await client.PostAsJsonAsync("/products", SampleProduct());

        Assert.Equal(HttpStatusCode.Unauthorized, resp.StatusCode);
    }

    [Fact]
    public async Task Post_requires_admin_role()
    {
        var client = NewClient().AsUser();

        var resp = await client.PostAsJsonAsync("/products", SampleProduct());

        Assert.Equal(HttpStatusCode.Forbidden, resp.StatusCode);
    }

    [Fact]
    public async Task Admin_can_create_then_read_back()
    {
        var client = NewClient().AsAdmin();

        var create = await client.PostAsJsonAsync("/products", SampleProduct("Created Coat"));
        Assert.Equal(HttpStatusCode.Created, create.StatusCode);
        Assert.NotNull(create.Headers.Location);

        var created = await create.Content.ReadFromJsonAsync<CreatedResponse>();
        var fetched = await client.GetFromJsonAsync<ProductView>($"/products/{created!.Id}");

        Assert.Equal("Created Coat", fetched!.Name);
        Assert.Equal("USD", fetched.Currency);
        Assert.Equal(99.00m, fetched.Price);
    }

    [Fact]
    public async Task Admin_create_with_invalid_body_returns_400()
    {
        var client = NewClient().AsAdmin();
        var invalid = new { name = "", description = "x", category = "Tops", price = 10m, currency = "DOLLARS", sizes = new[] { "M" } };

        var resp = await client.PostAsJsonAsync("/products", invalid);

        Assert.Equal(HttpStatusCode.BadRequest, resp.StatusCode);
    }
}
