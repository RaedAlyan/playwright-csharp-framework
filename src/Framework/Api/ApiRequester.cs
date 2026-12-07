using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace Framework.Api;

/// <summary>
/// Sends requests, as a logged-in user when it has a <paramref name="token"/> and anonymously otherwise, and
/// turns any response into an <see cref="ApiResponse{T}"/>.
/// </summary>
internal sealed class ApiRequester(HttpClient http, string? token)
{
    private static readonly JsonSerializerOptions webJson = new(JsonSerializerDefaults.Web);

    public Task<ApiResponse<T>> GetAsync<T>(string path) =>
        SendAsync<T>(new HttpRequestMessage(HttpMethod.Get, path));

    public Task<ApiResponse<T>> PostAsync<T>(string path, object body) =>
        SendAsync<T>(new HttpRequestMessage(HttpMethod.Post, path) { Content = JsonContent.Create(body, options: webJson) });

    public Task<ApiResponse<T>> PutAsync<T>(string path, object body) =>
        SendAsync<T>(new HttpRequestMessage(HttpMethod.Put, path) { Content = JsonContent.Create(body, options: webJson) });

    public Task<ApiResponse<NoBody>> DeleteAsync(string path) =>
        SendAsync<NoBody>(new HttpRequestMessage(HttpMethod.Delete, path));

    private async Task<ApiResponse<T>> SendAsync<T>(HttpRequestMessage request)
    {
        using (request)
        {
            // Set per request, not on the shared HttpClient, so that clients for different users never mix tokens.
            if (token is not null)
            {
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            }

            using var response = await http.SendAsync(request);
            return await ReadAsync<T>(response);
        }
    }

    private static async Task<ApiResponse<T>> ReadAsync<T>(HttpResponseMessage response)
    {
        if (response.IsSuccessStatusCode)
        {
            var body = response.StatusCode == HttpStatusCode.NoContent || response.Content.Headers.ContentLength == 0
                ? default
                : await response.Content.ReadFromJsonAsync<T>(webJson);
            return new ApiResponse<T>(response.StatusCode, body, null);
        }

        return new ApiResponse<T>(response.StatusCode, default, await TryReadProblemAsync(response));
    }

    /// <summary>The problem details in an error response, or null when the body is missing or not JSON.</summary>
    private static async Task<ProblemDetails?> TryReadProblemAsync(HttpResponseMessage response)
    {
        if (response.Content.Headers.ContentType?.MediaType is not ("application/problem+json" or "application/json"))
        {
            return null;
        }

        try
        {
            return await response.Content.ReadFromJsonAsync<ProblemDetails>(webJson);
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
