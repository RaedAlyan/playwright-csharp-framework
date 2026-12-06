using Framework.Configuration;

namespace Framework.Run;

/// <summary>
/// Prepares the Playground once per test run: checks it is up, then performs the single Reset (ADR-0001).
/// </summary>
public static class PlaygroundRun
{
    private static readonly TimeSpan healthTimeout = TimeSpan.FromSeconds(5);

    public static async Task PrepareAsync(PlaygroundSettings settings)
    {
        using var http = new HttpClient { BaseAddress = settings.BaseUrl, Timeout = healthTimeout };

        await EnsureHealthyAsync(http, settings.BaseUrl);
        await ResetAsync(http, settings.BaseUrl);
    }

    private static async Task EnsureHealthyAsync(HttpClient http, Uri baseUrl)
    {
        HttpResponseMessage response;
        try
        {
            response = await http.GetAsync("api/health");
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException)
        {
            throw new InvalidOperationException(
                $"The Playground is not answering at {baseUrl}. Start the Playground with ./run.sh " +
                "(or set PLAYGROUND__BASEURL to where it runs), then run the tests again.", e);
        }

        using (response)
        {
            if (!response.IsSuccessStatusCode)
            {
                throw new InvalidOperationException(
                    $"The Playground at {baseUrl} is not healthy: GET /api/health returned {(int)response.StatusCode}.");
            }
        }
    }

    private static async Task ResetAsync(HttpClient http, Uri baseUrl)
    {
        using var response = await http.PostAsync("api/test/reset", content: null);
        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException(
                $"The Reset failed at {baseUrl}: POST /api/test/reset returned {(int)response.StatusCode}. " +
                "The test endpoints exist only in Development mode, so start the Playground with ./run.sh.");
        }
    }
}
