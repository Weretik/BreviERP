using Microsoft.AspNetCore.RateLimiting;
using Production.Application.Features.Files.Queries.GetProductionFileContent;
using BuildingBlocks.Api.Errors;

namespace Production.Api.Endpoints.Files.GetProductionFileContent;

/// <summary>The bytes of a task's PDF or picture for the viewer; the CDN sends no CORS headers.</summary>
internal static class GetProductionFileContentEndpoint
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapGet("{id:int}/content", HandleAsync).WithName("getProductionFileContent").RequireRateLimiting("Upload")
            .WithSummary("The bytes of a production task's PDF or picture")
            .WithDescription("Page production-files or production-orders. Only a PDF or a JPEG, PNG, WebP or GIF picture; any other file, a deleted one or an old Google Drive link is 404 and opens by its link. Streams the file from the CDN through the API, up to 20 MB, so the Upload rate limit applies.")
            .Produces(StatusCodes.Status200OK, contentType: "application/pdf")
            .ProducesProblem(StatusCodes.Status404NotFound);

    private static async Task<IResult> HandleAsync(int id, [FromServices] ISender sender, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetProductionFileContentQuery(id), cancellationToken);
        return result.IsSuccess
            ? Results.File(result.Value.Content, result.Value.ContentType)
            : result.ToHttpResult();
    }
}
