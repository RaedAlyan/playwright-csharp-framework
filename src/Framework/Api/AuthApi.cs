namespace Framework.Api;

/// <summary>The Playground's auth endpoints.</summary>
public sealed class AuthApi
{
    private readonly ApiRequester requester;

    internal AuthApi(ApiRequester requester) => this.requester = requester;

    public Task<ApiResponse<AuthResponse>> RegisterAsync(string? email, string? password, string? fullName) =>
        requester.PostAsync<AuthResponse>("api/auth/register", new RegisterRequest(email, password, fullName));

    public Task<ApiResponse<AuthResponse>> LoginAsync(string? email, string? password) =>
        requester.PostAsync<AuthResponse>("api/auth/login", new LoginRequest(email, password));

    /// <summary>The user the client's token belongs to; 401 for an anonymous client or a bad token.</summary>
    public Task<ApiResponse<User>> MeAsync() => requester.GetAsync<User>("api/auth/me");
}
