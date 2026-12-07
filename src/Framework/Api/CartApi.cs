namespace Framework.Api;

/// <summary>The Playground's cart endpoints, for the user whose token the client sends.</summary>
public sealed class CartApi
{
    private readonly ApiRequester requester;

    internal CartApi(ApiRequester requester) => this.requester = requester;

    public Task<ApiResponse<ShoppingCart>> GetAsync() => requester.GetAsync<ShoppingCart>("api/cart");

    /// <summary>
    /// Adds <paramref name="quantity"/> of a product, on top of any already in the cart. A null quantity is sent
    /// as missing, which the Playground treats as 1.
    /// </summary>
    public Task<ApiResponse<ShoppingCart>> AddItemAsync(int? productId, int? quantity) =>
        requester.PostAsync<ShoppingCart>("api/cart/items", new AddCartItemRequest(productId, quantity));

    /// <summary>Sets the quantity of a product already in the cart; 404 when it is not in the cart.</summary>
    public Task<ApiResponse<ShoppingCart>> ChangeQuantityAsync(int productId, int? quantity) =>
        requester.PutAsync<ShoppingCart>($"api/cart/items/{productId}", new UpdateCartItemRequest(quantity));

    /// <summary>Removes a product from the cart: 204, or 404 when it is not in the cart.</summary>
    public Task<ApiResponse<NoBody>> RemoveItemAsync(int productId) =>
        requester.DeleteAsync($"api/cart/items/{productId}");

    /// <summary>Removes every item from the cart: 204, even when it was already empty.</summary>
    public Task<ApiResponse<NoBody>> EmptyAsync() => requester.DeleteAsync("api/cart");
}
