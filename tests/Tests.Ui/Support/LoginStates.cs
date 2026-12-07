using System.Text.Json;
using Framework.Api;
using Framework.Configuration;
using Framework.TestData;
using Microsoft.Playwright;

namespace Tests.Ui.Support;

/// <summary>
/// Browser logins without the login form, with the token and user in localStorage where the Test Shop keeps them.
/// The Seeded accounts' are made once per run: each logs in through the API and the result is saved as a Playwright
/// storage state file. A Throwaway user's is put straight into the test's own browser.
/// </summary>
internal static class LoginStates
{
    private const string TokenKey = "playground.token";
    private const string UserKey = "playground.user";

    private static readonly JsonSerializerOptions webJson = new(JsonSerializerDefaults.Web);

    /// <summary>The Seeded accounts that can log in (the locked one cannot).</summary>
    private static readonly SeededAccount[] accounts = [SeededAccounts.Admin, SeededAccounts.Customer, SeededAccounts.Jane];

    private static readonly Dictionary<SeededAccount, string> paths = [];

    public static async Task CreateAsync(PlaygroundSettings settings, string directory)
    {
        Directory.CreateDirectory(directory);
        using var api = new PlaygroundApiClient(settings);
        var origin = settings.BaseUrl.GetLeftPart(UriPartial.Authority);

        foreach (var account in accounts)
        {
            var login = await api.Auth.LoginAsync(account.Email, account.Password);
            if (login.Body is null)
            {
                throw new InvalidOperationException(
                    $"Could not log in as the Seeded account {account.Email}: the API returned {(int)login.StatusCode} {login.Problem?.Title}.");
            }

            var state = new
            {
                cookies = Array.Empty<object>(),
                origins = new[]
                {
                    new
                    {
                        origin,
                        localStorage = new[]
                        {
                            new { name = TokenKey, value = login.Body.Token },
                            new { name = UserKey, value = JsonSerializer.Serialize(login.Body.User, webJson) },
                        },
                    },
                },
            };

            var path = Path.Combine(directory, $"{account.Email}.json");
            await File.WriteAllTextAsync(path, JsonSerializer.Serialize(state));
            paths[account] = path;
        }
    }

    /// <summary>
    /// Logs <paramref name="page"/>'s browser in as <paramref name="user"/>: opens the Test Shop once to reach its
    /// localStorage and stores the token and user there. The next page opened starts logged in.
    /// </summary>
    public static async Task LogInAsync(IPage page, ThrowawayUser user)
    {
        await page.GotoAsync("/");
        await page.EvaluateAsync(
            "([tokenKey, token, userKey, user]) => { localStorage.setItem(tokenKey, token); localStorage.setItem(userKey, user); }",
            new[] { TokenKey, user.Token, UserKey, JsonSerializer.Serialize(user.User, webJson) });
    }

    /// <summary>The storage state file that starts a browser logged in as <paramref name="account"/>.</summary>
    public static string PathFor(SeededAccount account) =>
        paths.TryGetValue(account, out var path)
            ? path
            : throw new InvalidOperationException($"There is no login state for {account.Email}: only {string.Join(", ", accounts.Select(a => a.Email))} can start logged in.");
}
