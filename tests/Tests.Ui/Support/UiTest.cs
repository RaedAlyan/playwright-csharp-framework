using Allure.Net.Commons;
using Allure.NUnit;
using Framework.Configuration;
using Framework.TestData;
using Microsoft.Playwright;
using Microsoft.Playwright.NUnit;
using NUnit.Framework.Interfaces;

namespace Tests.Ui.Support;

/// <summary>
/// The base of every UI test: a fresh page per test, configured from <see cref="PlaygroundSettings"/>,
/// logged in as <see cref="StartAs"/> without the login form. A trace, screenshot and video are recorded
/// for every test and kept (and attached to Allure) only when it fails.
/// </summary>
[AllureNUnit]
public abstract class UiTest : PageTest
{
    private static readonly string videoDirectory = Path.Combine(Path.GetTempPath(), "playwright-framework-videos");

    /// <summary>Where the evidence of failed tests is kept, one folder per test.</summary>
    public static string EvidenceDirectory => Path.Combine(TestContext.CurrentContext.WorkDirectory, "playwright-evidence");

    /// <summary>
    /// The Seeded account the test starts logged in as, or null to start logged out. A test that changes a user's
    /// state starts logged out and calls <see cref="LogInAsAsync"/> with its own Throwaway user instead.
    /// </summary>
    protected virtual SeededAccount? StartAs => null;

    /// <summary>Logs the test's browser in as <paramref name="user"/> without the login form. Call it before opening the test's first page.</summary>
    protected Task LogInAsAsync(ThrowawayUser user) => LoginStates.LogInAsync(Page, user);

    public override Task<BrowserTypeLaunchOptions?> LaunchOptionsAsync() =>
        Task.FromResult<BrowserTypeLaunchOptions?>(new() { Headless = PlaygroundSettings.Current.Headless });

    public override BrowserNewContextOptions ContextOptions()
    {
        var options = base.ContextOptions();
        options.BaseURL = PlaygroundSettings.Current.BaseUrl.ToString();
        options.RecordVideoDir = videoDirectory;
        options.StorageStatePath = StartAs is { } account ? LoginStates.PathFor(account) : null;
        return options;
    }

    /// <summary>
    /// Names the browser in the test's Allure result. The parameter is part of the result's history id, so in the
    /// report that combines every browser's results each UI test shows once per browser instead of as retries of one test.
    /// </summary>
    [SetUp]
    public void NameTheBrowser() =>
        // A Parameter, not (name, value): that overload stores the value JSON-encoded, and the report would show "chromium" in quotes.
        AllureApi.AddTestParameter(new Parameter { name = "browser", value = PlaygroundSettings.Current.Browser });

    [SetUp]
    public Task StartTracing() =>
        Context.Tracing.StartAsync(new() { Title = TestContext.CurrentContext.Test.FullName, Screenshots = true, Snapshots = true });

    [TearDown]
    public async Task KeepEvidenceIfFailed()
    {
        var video = Page.Video!;
        if (TestContext.CurrentContext.Result.Outcome.Status != TestStatus.Failed)
        {
            await Context.Tracing.StopAsync();
            await Context.CloseAsync();
            await video.DeleteAsync();
            return;
        }

        var directory = Path.Combine(EvidenceDirectory, string.Join("_", TestContext.CurrentContext.Test.FullName.Split(Path.GetInvalidFileNameChars())));
        Directory.CreateDirectory(directory);
        var screenshotPath = Path.Combine(directory, "screenshot.png");
        var tracePath = Path.Combine(directory, "trace.zip");
        var videoPath = Path.Combine(directory, "video.webm");

        await Page.ScreenshotAsync(new() { Path = screenshotPath, FullPage = true });
        await Context.Tracing.StopAsync(new() { Path = tracePath });
        await Context.CloseAsync(); // The video is complete only once the context is closed.
        await video.SaveAsAsync(videoPath);
        await video.DeleteAsync();

        Attach("Screenshot", "image/png", screenshotPath);
        Attach("Playwright trace", "application/zip", tracePath);
        Attach("Video", "video/webm", videoPath);
    }

    private static void Attach(string name, string mimeType, string path)
    {
        AllureApi.AddAttachment(name, mimeType, path);
        TestContext.AddTestAttachment(path, name);
    }
}
