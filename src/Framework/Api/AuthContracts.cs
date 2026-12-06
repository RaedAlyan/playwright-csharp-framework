namespace Framework.Api;

public sealed record RegisterRequest(string? Email, string? Password, string? FullName);

public sealed record LoginRequest(string? Email, string? Password);

public sealed record AuthResponse(string Token, DateTime ExpiresAtUtc, User User);

public sealed record User(int Id, string Email, string FullName, string Role, DateTime CreatedAtUtc, bool IsLocked);
