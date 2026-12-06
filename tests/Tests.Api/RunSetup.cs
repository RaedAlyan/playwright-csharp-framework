using Framework.Configuration;
using Framework.Run;

// No namespace: a SetUpFixture outside any namespace runs once for the whole assembly.
[SetUpFixture]
public sealed class RunSetup
{
    [OneTimeSetUp]
    public Task PrepareThePlayground() => PlaygroundRun.PrepareAsync(PlaygroundSettings.Current);
}
