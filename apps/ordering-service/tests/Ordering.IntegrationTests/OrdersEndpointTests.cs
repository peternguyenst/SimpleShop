using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using Ordering.IntegrationTests.Infrastructure;
using Ordering.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Ordering.IntegrationTests;

/// <summary>
/// Controller-level integration tests: real HTTP pipeline (Ordering.Api) over a real Postgres
/// (Testcontainers), auth faked via <see cref="TestAuthHandler"/>, cross-service gateways stubbed.
/// We never touch repositories directly — checkout is driven through POST /orders.
/// </summary>
public sealed class OrdersEndpointTests(OrderingApiFixture fixture) : IClassFixture<OrderingApiFixture>
{
    private HttpClient NewClient() => fixture.Factory.CreateClient();

    private record OrderLineView(Guid ProductId, string ProductName, string Size, decimal UnitPrice, int Quantity, decimal LineTotal);
    private record OrderView(Guid Id, string UserId, string Status, DateTimeOffset PlacedAt, OrderLineView[] Lines, decimal Total);

    [Fact]
    public async Task Checkout_requires_authentication()
    {
        var client = NewClient().Anonymous();

        var resp = await client.PostAsync("/orders", content: null);

        Assert.Equal(HttpStatusCode.Unauthorized, resp.StatusCode);
    }

    [Fact]
    public async Task Checkout_places_order_then_reads_it_back()
    {
        var client = NewClient().AsUser("buyer-1");

        var create = await client.PostAsync("/orders", content: null);
        Assert.Equal(HttpStatusCode.Created, create.StatusCode);
        Assert.NotNull(create.Headers.Location);

        var placed = await create.Content.ReadFromJsonAsync<OrderView>();
        Assert.NotNull(placed);
        Assert.Equal("Placed", placed!.Status);
        Assert.Equal("buyer-1", placed.UserId);
        Assert.Equal(39.80m, placed.Total);
        var line = Assert.Single(placed.Lines);
        Assert.Equal("M", line.Size);
        Assert.Equal(2, line.Quantity);

        var fetched = await client.GetFromJsonAsync<OrderView>($"/orders/{placed.Id}");
        Assert.Equal(placed.Id, fetched!.Id);
    }

    [Fact]
    public async Task Checkout_writes_an_outbox_row_in_the_same_transaction()
    {
        var client = NewClient().AsUser("outbox-buyer");

        var create = await client.PostAsync("/orders", content: null);
        var placed = await create.Content.ReadFromJsonAsync<OrderView>();

        using var scope = fixture.Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<OrderingDbContext>();
        // The outbox row's Id is the event's OWN id (Shared.Messaging assigns EventId), not the order id —
        // locate this checkout's row by the order id embedded in its JSON payload.
        var outbox = await db.OutboxMessages.SingleAsync(m => m.Payload.Contains(placed!.Id.ToString()));

        Assert.Equal("OrderPlaced", outbox.Type);
        Assert.Null(outbox.ProcessedAt);          // not yet dispatched (that's the Worker's job)
        Assert.Contains("outbox-buyer", outbox.Payload);
    }

    [Fact]
    public async Task Checkout_with_empty_basket_returns_400()
    {
        var client = NewClient().AsUser("empty-user");

        var resp = await client.PostAsync("/orders", content: null);

        Assert.Equal(HttpStatusCode.BadRequest, resp.StatusCode);
    }

    [Fact]
    public async Task Get_returns_404_for_another_users_order()
    {
        var owner = NewClient().AsUser("owner-1");
        var create = await owner.PostAsync("/orders", content: null);
        var placed = await create.Content.ReadFromJsonAsync<OrderView>();

        var intruder = NewClient().AsUser("intruder-9");
        var resp = await intruder.GetAsync($"/orders/{placed!.Id}");

        Assert.Equal(HttpStatusCode.NotFound, resp.StatusCode);
    }

    [Fact]
    public async Task List_returns_only_the_callers_orders()
    {
        var client = NewClient().AsUser("lister-1");
        await client.PostAsync("/orders", content: null);

        var orders = await client.GetFromJsonAsync<List<OrderView>>("/orders");

        Assert.NotNull(orders);
        Assert.NotEmpty(orders!);
        Assert.All(orders!, o => Assert.Equal("lister-1", o.UserId));
    }
}
