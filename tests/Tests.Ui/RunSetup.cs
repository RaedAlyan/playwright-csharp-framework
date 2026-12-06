using Allure.Net.Commons;
using Framework.Configuration;
using Framework.Run;
using Tests.Ui.Support;

// No namespace: a SetUpFixture outside any namespace runs once for the whole assembly.
[SetUpFixture]
public sealed class RunSetup
{
    private IDisposable? run;

    [OneTimeSetUp]
    public async Task StartTheRun()
    {
        var settings = PlaygroundSettings.Current;

        // The Playwright NUnit base reads the browser from this variable; the settings are the one place to set it.
        Environment.SetEnvironmentVariable("BROWSER", settings.Browser);

        if (!RunResults.IsRetry)
        {
            AllureLifecycle.Instance.CleanupResultDirectory();
            RunResults.Delete(UiTest.EvidenceDirectory);
        }

        run = await PlaygroundRun.StartAsync(settings);
        await LoginStates.CreateAsync(settings, Path.Combine(TestContext.CurrentContext.WorkDirectory, "login-states"));
    }

    [OneTimeTearDown]
    public void EndTheRun() => run?.Dispose();
}
