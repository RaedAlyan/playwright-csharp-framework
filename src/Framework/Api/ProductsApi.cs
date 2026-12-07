namespace Framework.Api;

/// <summary>The Playground's read-only product endpoints.</summary>
public sealed class ProductsApi
{
    private readonly ApiRequester requester;

    internal ProductsApi(ApiRequester requester) => this.requester = requester;

    public Task<ApiResponse<PagedResult<Product>>> ListAsync(ProductQuery? query = null) =>
        requester.GetAsync<PagedResult<Product>>("api/products" + (query ?? new ProductQuery()).ToQueryString());

    public Task<ApiResponse<Product>> GetAsync(int id) =>
        requester.GetAsync<Product>($"api/products/{id}");
}
