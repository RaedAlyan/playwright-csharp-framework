using Framework.Configuration;

namespace Framework.Api;

/// <summary>Typed client for the Playground's REST API, grouped by area.</summary>
public sealed class PlaygroundApiClient : IDisposable
{
    private readonly HttpClient http;

    public PlaygroundApiClient(PlaygroundSettings settings)
    {
        http = new HttpClient
        {
            BaseAddress = settings.BaseUrl,
            Timeout = TimeSpan.FromSeconds(settings.RequestTimeoutSeconds),
        };
        var requester = new ApiRequester(http);
        Auth = new AuthApi(requester);
        Products = new ProductsApi(requester);
    }

    public AuthApi Auth { get; }

    public ProductsApi Products { get; }

    public void Dispose() => http.Dispose();
}
