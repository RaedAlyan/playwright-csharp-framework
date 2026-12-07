namespace Framework.Api;

/// <summary>Where an order is shipped. The Playground wants a phone of 7 to 15 digits, which may start with +.</summary>
public sealed record ShippingInfo(
    string? FullName,
    string? Address,
    string? City,
    string? PostalCode,
    string? Country,
    string? Phone);

/// <summary>
/// How an order is paid: <c>card</c>, <c>paypal</c> or <c>cash</c>. The card fields are needed for <c>card</c> only:
/// 16 digits, a future <c>MM/YY</c> expiry and a 3-digit CVV.
/// </summary>
public sealed record PaymentInfo(
    string? Method,
    string? CardHolder = null,
    string? CardNumber = null,
    string? CardExpiry = null,
    string? CardCvv = null);

public sealed record CreateOrderRequest(ShippingInfo? Shipping, PaymentInfo? Payment, string? DiscountCode);

/// <summary>A placed order. <see cref="Status"/> is Pending, Processing, Shipped, Delivered or Cancelled.</summary>
public sealed record Order(
    int Id,
    string Status,
    DateTime CreatedAtUtc,
    string UserEmail,
    decimal Subtotal,
    decimal Discount,
    decimal Shipping,
    decimal Total,
    string? DiscountCode,
    ShippingInfo ShippingInfo,
    string PaymentMethod,
    string? CardLast4,
    IReadOnlyList<OrderItem> Items);

public sealed record OrderItem(int ProductId, string ProductName, decimal UnitPrice, int Quantity, decimal LineTotal);

/// <summary>A discount code. <see cref="MinSubtotal"/> is the subtotal the code needs, 0 when it needs none.</summary>
public sealed record Discount(string Code, int Percent, decimal MinSubtotal, string Description);
