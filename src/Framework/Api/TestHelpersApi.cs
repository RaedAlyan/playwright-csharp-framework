namespace Framework.Api;

/// <summary>
/// The Playground's `/api/test/*` helpers, which exist only when it runs in Development mode. The Reset is not
/// here: only <see cref="Run.PlaygroundRun"/> performs it, once per run (ADR-0001).
/// </summary>
public sealed class TestHelpersApi
{
    private readonly ApiRequester requester;

    internal TestHelpersApi(ApiRequester requester) => this.requester = requester;

    /// <summary>
    /// A token for any existing user that lasts <paramref name="expiresInSeconds"/>; a negative lifetime gives an
    /// already-expired token. Changes nothing about the user, so it is safe for Seeded accounts.
    /// </summary>
    public Task<ApiResponse<AuthResponse>> CreateTokenAsync(string email, int expiresInSeconds) =>
        requester.PostAsync<AuthResponse>("api/test/token", new CreateTestTokenRequest(email, expiresInSeconds));
}

public sealed record CreateTestTokenRequest(string Email, int ExpiresInSeconds);
