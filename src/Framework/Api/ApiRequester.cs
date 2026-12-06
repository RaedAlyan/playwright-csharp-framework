using System.Net.Http.Json;
using System.Text.Json;

namespace Framework.Api;

/// <summary>Sends requests and turns any response into an <see cref="ApiResponse{T}"/>.</summary>
internal sealed class ApiRequester(HttpClient http)
{
    private static readonly JsonSerializerOptions json = new(JsonSerializerDefaults.Web);

    public async Task<ApiResponse<T>> PostAsync<T>(string path, object body)
    {
        using var response = await http.PostAsJsonAsync(path, body, json);
        return await ReadAsync<T>(response);
    }

    private static async Task<ApiResponse<T>> ReadAsync<T>(HttpResponseMessage response)
    {
        if (response.IsSuccessStatusCode)
        {
            var body = response.Content.Headers.ContentLength == 0
                ? default
                : await response.Content.ReadFromJsonAsync<T>(json);
            return new ApiResponse<T>(response.StatusCode, body, null);
        }

        var problem = response.Content.Headers.ContentType?.MediaType is "application/problem+json" or "application/json"
            ? await response.Content.ReadFromJsonAsync<ProblemDetails>(json)
            : null;
        return new ApiResponse<T>(response.StatusCode, default, problem);
    }
}
