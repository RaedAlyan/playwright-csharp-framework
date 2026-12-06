using Allure.Net.Commons;
using Framework.Configuration;
using Framework.Run;

// No namespace: a SetUpFixture outside any namespace runs once for the whole assembly.
[SetUpFixture]
public sealed class RunSetup
{
    private IDisposable? run;

    [OneTimeSetUp]
    public async Task StartTheRun()
    {
        if (!RunResults.IsRetry)
        {
            AllureLifecycle.Instance.CleanupResultDirectory();
        }

        run = await PlaygroundRun.StartAsync(PlaygroundSettings.Current);
    }

    [OneTimeTearDown]
    public void EndTheRun() => run?.Dispose();
}
