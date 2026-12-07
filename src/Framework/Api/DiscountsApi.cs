namespace Framework.Api;

/// <summary>The Playground's discount code lookup, which needs no login.</summary>
public sealed class DiscountsApi
{
    private readonly ApiRequester requester;

    internal DiscountsApi(ApiRequester requester) => this.requester = requester;

    /// <summary>A discount code (case ignored): 200, 400 when it has expired, 404 when it does not exist.</summary>
    public Task<ApiResponse<Discount>> GetAsync(string code) =>
        requester.GetAsync<Discount>($"api/discounts/{Uri.EscapeDataString(code)}");
}
