namespace Framework.Api;

/// <summary>The Playground's auth endpoints.</summary>
public sealed class AuthApi
{
    private readonly ApiRequester requester;

    internal AuthApi(ApiRequester requester) => this.requester = requester;

    public Task<ApiResponse<AuthResponse>> LoginAsync(string? email, string? password) =>
        requester.PostAsync<AuthResponse>("api/auth/login", new LoginRequest(email, password));
}
