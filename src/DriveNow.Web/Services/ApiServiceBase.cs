using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using DriveNow.Services.Auth;

namespace DriveNow.Services;

// Shared HTTP handling for the API services: attaches the signed-in user's token,
// sends the request, maps the response to an ApiResult<T> and turns failures into
// messages that can be shown to staff.
public abstract class ApiServiceBase(HttpClient http, DriveNowAuthStateProvider auth, ILogger logger)
{
    protected static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    protected HttpClient Http { get; } = http;

    protected async Task<ApiResult<T>> SendAsync<T>(Func<HttpClient, Task<HttpResponseMessage>> request)
    {
        try
        {
            var token = await auth.GetTokenAsync();
            Http.DefaultRequestHeaders.Authorization =
                token is null ? null : new AuthenticationHeaderValue("Bearer", token);

            using var response = await request(Http);
            var body = await response.Content.ReadAsStringAsync();

            // The API no longer accepts the token (expired, or the API restarted).
            // Signing out sends the user back to the login page.
            if (response.StatusCode == HttpStatusCode.Unauthorized && token is not null)
            {
                await auth.SignOutAsync();
                return ApiResult<T>.Fail("Your session has expired. Please sign in again.", response.StatusCode);
            }

            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning("API call to {Url} failed with {Status}: {Body}",
                    response.RequestMessage?.RequestUri, (int)response.StatusCode, body);
                return ApiResult<T>.Fail(ReadErrorMessage(body, response.StatusCode), response.StatusCode);
            }

            // PUT/DELETE usually return 204 No Content.
            var data = string.IsNullOrWhiteSpace(body) ? default : JsonSerializer.Deserialize<T>(body, JsonOptions);
            return ApiResult<T>.Ok(data);
        }
        catch (HttpRequestException ex)
        {
            logger.LogError(ex, "API unreachable");
            return ApiResult<T>.Fail("Could not reach the DriveNow server. Please check your connection and try again.");
        }
        catch (TaskCanceledException ex)
        {
            logger.LogError(ex, "API request timed out");
            return ApiResult<T>.Fail("The server took too long to respond. Please try again.");
        }
        catch (JsonException ex)
        {
            logger.LogError(ex, "API returned unexpected data");
            return ApiResult<T>.Fail("The server returned data in an unexpected format.");
        }
    }

    protected async Task<ApiResult> SendAsync(Func<HttpClient, Task<HttpResponseMessage>> request)
    {
        var result = await SendAsync<JsonElement>(request);
        return result.Success ? ApiResult.Ok() : ApiResult.Fail(result.Error!, result.StatusCode);
    }

    protected Task<ApiResult<T>> GetAsync<T>(string url) => SendAsync<T>(c => c.GetAsync(url));

    // Pulls a readable message out of an error body (ASP.NET validation
    // problem details, { "message": ... }, or plain text), falling back to
    // a generic message for the status code.
    private static string ReadErrorMessage(string body, HttpStatusCode status)
    {
        var message = ExtractMessage(body);

        // Bodies like "Not Found" just repeat the status code; prefer the friendlier text.
        var repeatsStatus = message?.Replace(" ", "").Equals(status.ToString(), StringComparison.OrdinalIgnoreCase) == true;
        if (!string.IsNullOrWhiteSpace(message) && !repeatsStatus)
            return message;

        return status switch
        {
            HttpStatusCode.Forbidden => "You don't have permission to do that.",
            HttpStatusCode.NotFound => "The requested record was not found.",
            HttpStatusCode.Conflict => "This change conflicts with existing data.",
            HttpStatusCode.BadRequest => "The server rejected the data. Please check the form and try again.",
            _ when (int)status >= 500 => "The server encountered an error. Please try again later.",
            _ => $"Request failed ({(int)status})."
        };
    }

    private static string? ExtractMessage(string body)
    {
        if (!string.IsNullOrWhiteSpace(body))
        {
            try
            {
                using var doc = JsonDocument.Parse(body);
                var root = doc.RootElement;

                if (root.ValueKind == JsonValueKind.String)
                    return root.GetString()!;

                if (root.ValueKind == JsonValueKind.Object)
                {
                    if (root.TryGetProperty("errors", out var errors) && errors.ValueKind == JsonValueKind.Object)
                    {
                        var messages = errors.EnumerateObject()
                            .SelectMany(e => e.Value.ValueKind == JsonValueKind.Array
                                ? e.Value.EnumerateArray().Select(m => m.GetString())
                                : [e.Value.ToString()])
                            .Where(m => !string.IsNullOrWhiteSpace(m));
                        var joined = string.Join(" ", messages);
                        if (joined.Length > 0) return joined;
                    }

                    foreach (var key in new[] { "message", "detail", "title" })
                        if (root.TryGetProperty(key, out var value) && value.ValueKind == JsonValueKind.String)
                            return value.GetString()!;
                }
            }
            catch (JsonException)
            {
                // Not JSON: use short plain-text bodies as they are.
                if (body.Length <= 200) return body.Trim();
            }
        }

        return null;
    }
}
