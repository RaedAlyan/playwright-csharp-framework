using System.Net;

namespace Framework.Api;

/// <summary>
/// The outcome of one Playground API call. Never thrown for 4xx/5xx: tests assert on the status code,
/// the typed <see cref="Body"/> on success, or the <see cref="Problem"/> on failure.
/// </summary>
public sealed record ApiResponse<T>(HttpStatusCode StatusCode, T? Body, ProblemDetails? Problem);

/// <summary>An RFC 9457 problem details error body, with per-field validation errors when present.</summary>
public sealed record ProblemDetails(
    string? Type,
    string? Title,
    int? Status,
    string? Detail,
    IReadOnlyDictionary<string, string[]>? Errors);

/// <summary>The body type of a call that answers with no body on success, such as a 204 No Content.</summary>
public sealed record NoBody;
