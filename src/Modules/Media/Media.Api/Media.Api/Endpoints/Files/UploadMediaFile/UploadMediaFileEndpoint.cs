using Microsoft.AspNetCore.RateLimiting;
using Media.Application.Features.Files.Commands.UploadMediaFile;
using Media.Application.Features.Files.Shared;
using BuildingBlocks.Api.Errors;

namespace Media.Api.Endpoints.Files.UploadMediaFile;

/// <summary>Uploads one photo (multipart: <c>file</c>, optional <c>folderId</c>); size and preview are made on the way.</summary>
internal static class UploadMediaFileEndpoint
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapPost("", HandleAsync).WithName("uploadMediaFile").RequireRateLimiting("Upload")
            .WithSummary("Upload one photo or PDF document into a folder")
            .WithDescription("JPG, PNG, WebP or PDF (CAT-020). The file is stored on the CDN first; the library row is created only after the CDN accepted it. A PDF becomes kind=document with its page count and no preview; without folderId it goes to the folder «Паспорти моделей». A PDF whose name (trimmed, single spaces, case ignored) equals a document in the target folder replaces that document's content and keeps its id and links; the answer then has replaced=true. Upload several files with several requests; above the Upload limit the answer is 429 with Retry-After.").Produces<UploadedMediaFileResponse>()
            .Accepts<IFormFile>("multipart/form-data").ProducesProblem(StatusCodes.Status400BadRequest)
            .DisableAntiforgery()
            .WithMetadata(new RequestSizeLimitAttribute(MediaAccess.MaxRequestBytes),
                new RequestFormLimitsAttribute { MultipartBodyLengthLimit = MediaAccess.MaxRequestBytes });

    /// <param name="file">The photo; required.</param>
    /// <param name="folderId">Target folder; empty for the library root.</param>
    private static async Task<IResult> HandleAsync(IFormFile? file, [FromForm] int? folderId,
        [FromServices] ISender sender, CancellationToken cancellationToken)
    {
        if (file is null) return ApiProblems.BadRequest("Оберіть файл.");
        await using var content = file.OpenReadStream();
        return (await sender.Send(new UploadMediaFileCommand(content, file.FileName, file.ContentType, file.Length,
            folderId), cancellationToken)).ToHttpResult();
    }
}

