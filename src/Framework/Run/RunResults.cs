namespace Framework.Run;

/// <summary>
/// The results an earlier run left behind (Allure results, Playwright evidence). A run removes them
/// before it starts, unless it is the CI retry of failing tests, whose results must sit alongside the
/// first attempt's so that scripts/allure-report.sh can mark tests that passed only on the retry as flaky.
/// </summary>
public static class RunResults
{
    /// <summary>Set to 1 by scripts/test-with-retry.sh for its second attempt.</summary>
    public const string RetryEnvironmentVariable = "TEST_RUN_IS_RETRY";

    public static bool IsRetry => Environment.GetEnvironmentVariable(RetryEnvironmentVariable) == "1";

    public static void Delete(string directory)
    {
        if (Directory.Exists(directory))
        {
            Directory.Delete(directory, recursive: true);
        }
    }
}
