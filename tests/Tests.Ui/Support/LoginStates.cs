using System.Text.Json;
using Framework.Api;
using Framework.Configuration;
using Framework.TestData;

namespace Tests.Ui.Support;

/// <summary>
/// Browser login states for the Seeded accounts, made once per run without the login form: each account
/// logs in through the API and the result is saved as a Playwright storage state file, with the token and
/// user in localStorage where the Test Shop keeps them.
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

    /// <summary>The storage state file that starts a browser logged in as <paramref name="account"/>.</summary>
    public static string PathFor(SeededAccount account) =>
        paths.TryGetValue(account, out var path)
            ? path
            : throw new InvalidOperationException($"There is no login state for {account.Email}: only {string.Join(", ", accounts.Select(a => a.Email))} can start logged in.");
}
