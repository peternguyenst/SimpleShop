using Catalog.Application.Contracts.Products;
using Catalog.Application.Products;
using Catalog.UnitTests.Doubles;
using FluentValidation;
using Xunit;

namespace Catalog.UnitTests;

public class CreateProductUseCaseTests
{
    private static CreateProductUseCase BuildUseCase(FakeProductRepository repo) =>
        new(new CreateProductCommandValidator(), repo, repo);

    [Fact]
    public async Task Creates_product_and_commits_once()
    {
        var repo = new FakeProductRepository();
        var useCase = BuildUseCase(repo);

        var id = await useCase.ExecuteAsync(new CreateProductCommand(
            "Hoodie", "warm", "Outerwear", 45m, "USD", new[] { "M", "L" }));

        Assert.Single(repo.Items);
        Assert.Equal(id, repo.Items[0].Id);
        Assert.Equal(1, repo.SaveChangesCallCount);
    }

    [Fact]
    public async Task Rejects_invalid_command_without_persisting()
    {
        var repo = new FakeProductRepository();
        var useCase = BuildUseCase(repo);

        // Blank name + bad currency -> validation should fail before any persistence.
        var invalid = new CreateProductCommand("", "warm", "Outerwear", 45m, "DOLLARS", new[] { "M" });

        await Assert.ThrowsAsync<ValidationException>(() => useCase.ExecuteAsync(invalid));
        Assert.Empty(repo.Items);
        Assert.Equal(0, repo.SaveChangesCallCount);
    }
}

public class GetProductByIdUseCaseTests
{
    [Fact]
    public async Task Returns_null_when_missing()
    {
        var repo = new FakeProductRepository();
        var useCase = new GetProductByIdUseCase(repo);

        var result = await useCase.ExecuteAsync(Guid.NewGuid());

        Assert.Null(result);
    }
}
