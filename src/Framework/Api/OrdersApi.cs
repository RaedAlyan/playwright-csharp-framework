namespace Framework.Api;

/// <summary>The Playground's order endpoints, for the user whose token the client sends.</summary>
public sealed class OrdersApi
{
    private readonly ApiRequester requester;

    internal OrdersApi(ApiRequester requester) => this.requester = requester;

    /// <summary>
    /// Checks out the whole cart: 201 with the order, 400 for an empty cart or a bad discount code, 402 for a
    /// declined card, 409 when a product no longer has the stock.
    /// </summary>
    public Task<ApiResponse<Order>> CheckOutAsync(CreateOrderRequest request) =>
        requester.PostAsync<Order>("api/orders", request);

    /// <summary>The user's orders, newest first; only those with <paramref name="status"/> when one is given.</summary>
    public Task<ApiResponse<IReadOnlyList<Order>>> ListAsync(string? status = null) =>
        requester.GetAsync<IReadOnlyList<Order>>(
            "api/orders" + (status is null ? "" : $"?status={Uri.EscapeDataString(status)}"));

    /// <summary>One order: 404 when it does not exist, 403 when it belongs to another user.</summary>
    public Task<ApiResponse<Order>> GetAsync(int id) => requester.GetAsync<Order>($"api/orders/{id}");
}
