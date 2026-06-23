using Basket.Application.Baskets;
using Basket.Application.Contracts.Baskets;
using Basket.Domain.Exceptions;
using Basket.UnitTests.Doubles;
using FluentValidation;
using Xunit;

namespace Basket.UnitTests;

public class AddItemUseCaseTests
{
    private static AddItemUseCase BuildUseCase(FakeBasketRepository repo, FakeCatalogGateway catalog) =>
        new(new AddItemCommandValidator(), repo, catalog);

    [Fact]
    public async Task Adds_item_snapshotting_catalog_price_and_persists()
    {
        var repo = new FakeBasketRepository();
        var catalog = new FakeCatalogGateway();
        var product = catalog.Add("Hoodie", 45m, "USD");
        var useCase = BuildUseCase(repo, catalog);

        var basket = await useCase.ExecuteAsync(new AddItemCommand("user-1", product.Id, "M", 2));

        var line = Assert.Single(basket.Items);
        Assert.Equal("Hoodie", line.ProductName);
        Assert.Equal(45m, line.UnitPrice);
        Assert.Equal(90m, line.LineTotal);
        Assert.Equal(90m, basket.Total);
        Assert.Equal(1, repo.SaveCallCount);
    }

    [Fact]
    public async Task Unknown_product_throws_and_does_not_persist()
    {
        var repo = new FakeBasketRepository();
        var catalog = new FakeCatalogGateway();
        var useCase = BuildUseCase(repo, catalog);

        await Assert.ThrowsAsync<ProductNotFoundException>(() =>
            useCase.ExecuteAsync(new AddItemCommand("user-1", Guid.NewGuid(), "M", 1)));

        Assert.Equal(0, repo.SaveCallCount);
    }

    [Fact]
    public async Task Invalid_command_fails_validation_before_catalog_lookup()
    {
        var repo = new FakeBasketRepository();
        var catalog = new FakeCatalogGateway();
        var useCase = BuildUseCase(repo, catalog);

        // Zero quantity + blank size -> validation should fail before any persistence.
        var invalid = new AddItemCommand("user-1", Guid.NewGuid(), "", 0);

        await Assert.ThrowsAsync<ValidationException>(() => useCase.ExecuteAsync(invalid));
        Assert.Equal(0, repo.SaveCallCount);
    }
}

public class RemoveItemUseCaseTests
{
    [Fact]
    public async Task Returns_null_when_basket_missing()
    {
        var repo = new FakeBasketRepository();
        var useCase = new RemoveItemUseCase(repo);

        var result = await useCase.ExecuteAsync(new RemoveItemCommand("nobody", Guid.NewGuid(), "M"));

        Assert.Null(result);
    }
}

public class GetBasketUseCaseTests
{
    [Fact]
    public async Task Returns_empty_basket_when_none_exists()
    {
        var repo = new FakeBasketRepository();
        var useCase = new GetBasketUseCase(repo);

        var result = await useCase.ExecuteAsync("user-1");

        Assert.Equal("user-1", result.UserId);
        Assert.Empty(result.Items);
        Assert.Equal(0m, result.Total);
    }
}

public class ClearBasketUseCaseTests
{
    [Fact]
    public async Task Deletes_via_repository()
    {
        var repo = new FakeBasketRepository();
        var useCase = new ClearBasketUseCase(repo);

        await useCase.ExecuteAsync("user-1");

        Assert.Equal(1, repo.DeleteCallCount);
    }
}
