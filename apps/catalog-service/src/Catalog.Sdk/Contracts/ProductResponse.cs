namespace Catalog.Sdk.Contracts;

/// <summary>Published wire contract for a product. Consumers deserialize catalog responses into this.</summary>
public record ProductResponse(
    Guid Id,
    string Name,
    string Description,
    string Category,
    decimal Price,
    string Currency,
    IReadOnlyCollection<string> Sizes);
