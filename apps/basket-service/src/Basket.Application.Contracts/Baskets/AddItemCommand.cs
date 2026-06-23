namespace Basket.Application.Contracts.Baskets;

/// <summary>Add (or increment) a line in the caller's basket. <c>UserId</c> is the resolved caller, not client input.</summary>
public record AddItemCommand(
    string UserId,
    Guid ProductId,
    string Size,
    int Quantity);
