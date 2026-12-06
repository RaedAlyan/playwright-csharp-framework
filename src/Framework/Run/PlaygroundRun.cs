using System.Security.Cryptography;
using System.Text;
using Framework.Configuration;

namespace Framework.Run;

/// <summary>
/// Starts a test run against the Playground: checks it is up, takes the Playground for this run, then
/// performs the run's single Reset (ADR-0001). Only one run at a time has the Playground (ADR-0002), so a
/// run started alongside, such as the other test project under `dotnet test`, waits until this one ends.
/// </summary>
public static class PlaygroundRun
{
    private static readonly TimeSpan lockPollInterval = TimeSpan.FromMilliseconds(200);
    private static readonly TimeSpan lockTimeout = TimeSpan.FromMinutes(30);

    /// <summary>Starts the run. Dispose the result when the run ends, to let the next run have the Playground.</summary>
    public static async Task<IDisposable> StartAsync(PlaygroundSettings settings)
    {
        using var http = new HttpClient { BaseAddress = settings.BaseUrl, Timeout = TimeSpan.FromSeconds(settings.HealthCheckTimeoutSeconds) };

        // Before waiting for the lock, so that a stopped Playground fails the run at once even while another run has it.
        await EnsureHealthyAsync(http);

        var playground = await TakePlaygroundAsync(settings.BaseUrl);
        try
        {
            await ResetAsync(http);
            return playground;
        }
        catch
        {
            playground.Dispose();
            throw;
        }
    }

    /// <summary>
    /// Holds a lock file for the Playground at <paramref name="baseUrl"/>, shared by every process on this machine.
    /// The operating system releases it if the process dies.
    /// </summary>
    private static async Task<FileStream> TakePlaygroundAsync(Uri baseUrl)
    {
        var name = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(baseUrl.ToString())))[..16];
        var path = Path.Combine(Path.GetTempPath(), $"playground-run-{name}.lock");
        var waitUntil = DateTime.UtcNow + lockTimeout;

        while (true)
        {
            try
            {
                return new FileStream(path, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
            }
            catch (IOException) when (DateTime.UtcNow < waitUntil)
            {
                await Task.Delay(lockPollInterval);
            }
            catch (IOException e)
            {
                throw new InvalidOperationException(
                    $"Another test run has had the Playground at {baseUrl} for {lockTimeout.TotalMinutes} minutes. " +
                    $"Stop it, or delete {path} if no test run is going on.", e);
            }
        }
    }

    private static async Task EnsureHealthyAsync(HttpClient http)
    {
        var baseUrl = http.BaseAddress;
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

    private static async Task ResetAsync(HttpClient http)
    {
        var baseUrl = http.BaseAddress;
        using var response = await http.PostAsync("api/test/reset", content: null);
        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException(
                $"The Reset failed at {baseUrl}: POST /api/test/reset returned {(int)response.StatusCode}. " +
                "The test endpoints exist only in Development mode, so start the Playground with ./run.sh.");
        }
    }
}
