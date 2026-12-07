namespace Framework.Api;

public sealed record AddCartItemRequest(int? ProductId, int? Quantity);

public sealed record UpdateCartItemRequest(int? Quantity);

/// <summary>A user's cart with its totals. Shipping is $5.99, and free on an empty cart or from $50.</summary>
public sealed record ShoppingCart(
    IReadOnlyList<CartItem> Items,
    int TotalQuantity,
    decimal Subtotal,
    decimal Shipping,
    decimal Total);

public sealed record CartItem(
    int ProductId,
    string ProductName,
    decimal UnitPrice,
    int Quantity,
    decimal LineTotal,
    int Stock);
