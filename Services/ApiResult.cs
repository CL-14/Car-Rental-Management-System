using System.Net;

namespace DriveNow.Services;

/// Outcome of an API call. Components check <see cref="Success"/> and show
/// <see cref="Error"/> instead of dealing with exceptions or status codes.

public class ApiResult
{
    public bool Success { get; init; }
    public string? Error { get; init; }
    public HttpStatusCode? StatusCode { get; init; }

    public bool IsConflict => StatusCode == HttpStatusCode.Conflict;

    public static ApiResult Ok() => new() { Success = true };

    public static ApiResult Fail(string error, HttpStatusCode? status = null) =>
        new() { Error = error, StatusCode = status };
}

public class ApiResult<T> : ApiResult
{
    public T? Data { get; init; }

    public static ApiResult<T> Ok(T? data) => new() { Success = true, Data = data };

    public new static ApiResult<T> Fail(string error, HttpStatusCode? status = null) =>
        new() { Error = error, StatusCode = status };
}
