using Framework.Configuration;

namespace Framework.Api;

/// <summary>
/// Typed client for the Playground's REST API, grouped by area. A new client is anonymous; <see cref="WithToken"/>
/// gives one that calls the API as a logged-in user.
/// </summary>
public sealed class PlaygroundApiClient : IDisposable
{
    private readonly HttpClient http;
    private readonly bool ownsHttp;

    public PlaygroundApiClient(PlaygroundSettings settings)
        : this(
            new HttpClient
            {
                BaseAddress = settings.BaseUrl,
                Timeout = TimeSpan.FromSeconds(settings.RequestTimeoutSeconds),
            },
            token: null,
            ownsHttp: true)
    {
    }

    private PlaygroundApiClient(HttpClient http, string? token, bool ownsHttp)
    {
        this.http = http;
        this.ownsHttp = ownsHttp;
        var requester = new ApiRequester(http, token);
        Auth = new AuthApi(requester);
        Products = new ProductsApi(requester);
        Cart = new CartApi(requester);
        Discounts = new DiscountsApi(requester);
        Orders = new OrdersApi(requester);
        TestHelpers = new TestHelpersApi(requester);
    }

    public AuthApi Auth { get; }

    public ProductsApi Products { get; }

    /// <summary>The logged-in user's cart; needs a client from <see cref="WithToken"/>.</summary>
    public CartApi Cart { get; }

    /// <summary>Discount code lookup; works anonymously.</summary>
    public DiscountsApi Discounts { get; }

    /// <summary>The logged-in user's orders; needs a client from <see cref="WithToken"/>.</summary>
    public OrdersApi Orders { get; }

    public TestHelpersApi TestHelpers { get; }

    /// <summary>
    /// A client that sends <paramref name="token"/> as a Bearer token with every call. It shares this client's
    /// connection, so it needs no disposing and stops working once this client is disposed.
    /// </summary>
    public PlaygroundApiClient WithToken(string token) => new(http, token, ownsHttp: false);

    public void Dispose()
    {
        if (ownsHttp)
        {
            http.Dispose();
        }
    }
}
