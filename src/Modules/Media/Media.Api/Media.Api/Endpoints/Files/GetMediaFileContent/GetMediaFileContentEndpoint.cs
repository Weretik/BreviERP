using Microsoft.AspNetCore.RateLimiting;
using Media.Application.Features.Files.Queries.GetMediaFileContent;
using BuildingBlocks.Api.Errors;

namespace Media.Api.Endpoints.Files.GetMediaFileContent;

/// <summary>The bytes of a PDF document for pdf.js in the Admin; the CDN sends no CORS headers (CAT-020).</summary>
internal static class GetMediaFileContentEndpoint
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapGet("{id:int}/content", HandleAsync).WithName("getMediaFileContent").RequireRateLimiting("Upload")
            .WithSummary("The bytes of a PDF document of the library")
            .WithDescription("Only documents (kind=document); a photo or a missing file is 404. Streams the file from the CDN through the API, so pdf.js on the Admin origin can read it. Up to 20 MB, so the Upload rate limit applies.")
            .Produces(StatusCodes.Status200OK, contentType: "application/pdf")
            .ProducesProblem(StatusCodes.Status404NotFound);

    private static async Task<IResult> HandleAsync(int id, [FromServices] ISender sender, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetMediaFileContentQuery(id), cancellationToken);
        return result.IsSuccess
            ? Results.File(result.Value.Content, result.Value.ContentType)
            : result.ToHttpResult();
    }
}
