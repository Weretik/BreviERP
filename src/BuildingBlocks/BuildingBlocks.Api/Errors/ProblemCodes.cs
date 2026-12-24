using Microsoft.AspNetCore.Http;

namespace BuildingBlocks.Api.Errors;

/// <summary>
/// The machine-readable <c>code</c> of every error answer. A rule's own error code wins on 400; otherwise the code
/// follows the HTTP status.
/// </summary>
public static class ProblemCodes
{
    public const string Validation = "validation";
    public const string InvalidRequest = "invalid_request";
    /// <summary>A cookie session request without a valid CSRF header: the page is stale and needs a reload.</summary>
    public const string InvalidCsrfToken = "invalid_csrf_token";
    public const string Unauthorized = "unauthorized";
    public const string Forbidden = "forbidden";
    public const string NotFound = "not_found";
    public const string Conflict = "conflict";
    public const string Gone = "gone";
    public const string Refused = "refused";
    public const string TooManyRequests = "too_many_requests";
    public const string Unavailable = "unavailable";
    public const string Unexpected = "unexpected";

    /// <summary>The code of an error answer that carries no code of its own (binding failure, 401/403, 429, 500).</summary>
    public static string ForStatus(int status) => status switch
    {
        StatusCodes.Status401Unauthorized => Unauthorized,
        StatusCodes.Status403Forbidden => Forbidden,
        StatusCodes.Status404NotFound => NotFound,
        StatusCodes.Status409Conflict => Conflict,
        StatusCodes.Status410Gone => Gone,
        StatusCodes.Status422UnprocessableEntity => Refused,
        StatusCodes.Status429TooManyRequests => TooManyRequests,
        StatusCodes.Status503ServiceUnavailable => Unavailable,
        >= 500 => Unexpected,
        _ => InvalidRequest,
    };
}
