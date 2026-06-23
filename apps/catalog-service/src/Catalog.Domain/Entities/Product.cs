using Catalog.Domain.Common;
using Catalog.Domain.ValueObjects;

namespace Catalog.Domain.Entities;

/// <summary>A sellable clothing product. Stock is owned by inventory-service, not here.</summary>
public class Product : Entity
{
    private readonly List<string> _sizes = new();

    // EF Core materialization ctor.
    private Product() { }

    private Product(string name, string description, string category, Money price, IEnumerable<string> sizes)
    {
        Name = name;
        Description = description;
        Category = category;
        Price = price;
        _sizes.AddRange(sizes);
    }

    public string Name { get; private set; } = default!;
    public string Description { get; private set; } = default!;
    public string Category { get; private set; } = default!;
    public Money Price { get; private set; } = default!;
    public IReadOnlyCollection<string> Sizes => _sizes.AsReadOnly();

    public static Product Create(string name, string description, string category, Money price, IEnumerable<string> sizes)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Name is required.", nameof(name));
        if (string.IsNullOrWhiteSpace(category)) throw new ArgumentException("Category is required.", nameof(category));
        var sizeList = (sizes ?? Enumerable.Empty<string>()).Where(s => !string.IsNullOrWhiteSpace(s)).ToList();
        if (sizeList.Count == 0) throw new ArgumentException("A product needs at least one size.", nameof(sizes));
        return new Product(name.Trim(), description?.Trim() ?? string.Empty, category.Trim(), price, sizeList);
    }

    public void Reprice(Money newPrice) => Price = newPrice;
}
