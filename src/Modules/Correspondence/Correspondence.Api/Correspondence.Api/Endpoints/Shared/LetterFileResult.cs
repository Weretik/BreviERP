using Correspondence.Application.Features.Letters.Shared;

namespace Correspondence.Api.Endpoints.Shared;

/// <summary>
/// A file of a letter comes from outside: it is always a download, never shown by the browser, and its type is not
/// guessed (MAIL-001 R-15).
/// </summary>
internal static class LetterFileResult
{
    public static IResult ToFileResult(this Result<LetterFile> result, HttpResponse response)
    {
        if (!result.IsSuccess) return result.ToHttpResult();
        response.Headers.XContentTypeOptions = "nosniff";
        response.Headers.CacheControl = "private, no-store";
        return Results.File(result.Value.Content, "application/octet-stream", result.Value.FileName);
    }
}
