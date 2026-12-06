using Microsoft.Extensions.Configuration;

namespace Framework.Configuration;

/// <summary>
/// Settings for reaching the Playground. Read from appsettings.json; every value can be
/// overridden by an environment variable such as PLAYGROUND__BASEURL.
/// </summary>
public sealed class PlaygroundSettings
{
    private const string SectionName = "Playground";

    private static readonly Lazy<PlaygroundSettings> current = new(Load);

    /// <summary>The settings for this test run.</summary>
    public static PlaygroundSettings Current => current.Value;

    public Uri BaseUrl { get; init; } = new("http://localhost:5080");

    public int RequestTimeoutSeconds { get; init; } = 30;

    /// <summary>How long the run setup waits for the Playground's health check before failing the run.</summary>
    public int HealthCheckTimeoutSeconds { get; init; } = 5;

    /// <summary>The browser the UI tests run in: chromium, firefox or webkit.</summary>
    public string Browser { get; init; } = "chromium";

    /// <summary>False to watch the UI tests run in a visible browser window.</summary>
    public bool Headless { get; init; } = true;

    private static PlaygroundSettings Load()
    {
        var configuration = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.json", optional: false)
            .AddEnvironmentVariables()
            .Build();

        return configuration.GetSection(SectionName).Get<PlaygroundSettings>(options => options.ErrorOnUnknownConfiguration = true)
            ?? new PlaygroundSettings();
    }
}
