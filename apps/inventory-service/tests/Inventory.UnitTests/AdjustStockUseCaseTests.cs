using Inventory.Application.Contracts.Inventory;
using Inventory.Application.Inventory;
using Inventory.UnitTests.Doubles;
using FluentValidation;
using Xunit;

namespace Inventory.UnitTests;

public class AdjustStockUseCaseTests
{
    private static AdjustStockUseCase BuildUseCase(FakeStockRepository repo) =>
        new(new AdjustStockCommandValidator(), repo, repo);

    [Fact]
    public async Task Creates_sku_on_first_adjust_and_commits()
    {
        var repo = new FakeStockRepository();
        var useCase = BuildUseCase(repo);
        var pid = Guid.NewGuid();

        var result = await useCase.ExecuteAsync(new AdjustStockCommand(pid, "M", 7));

        Assert.Single(repo.Items);
        Assert.Equal(7, repo.Items[0].Available);
        Assert.Equal(1, repo.SaveChangesCallCount);
        Assert.Contains(result.Stocks, s => s.Size == "M" && s.Available == 7);
    }

    [Fact]
    public async Task Rejects_zero_delta_without_persisting()
    {
        var repo = new FakeStockRepository();
        var useCase = BuildUseCase(repo);

        await Assert.ThrowsAsync<ValidationException>(() =>
            useCase.ExecuteAsync(new AdjustStockCommand(Guid.NewGuid(), "M", 0)));

        Assert.Empty(repo.Items);
        Assert.Equal(0, repo.SaveChangesCallCount);
    }
}

public class GetProductInventoryUseCaseTests
{
    [Fact]
    public async Task Returns_null_when_no_stock_rows()
    {
        var repo = new FakeStockRepository();
        var useCase = new GetProductInventoryUseCase(repo);

        var result = await useCase.ExecuteAsync(Guid.NewGuid());

        Assert.Null(result);
    }
}
