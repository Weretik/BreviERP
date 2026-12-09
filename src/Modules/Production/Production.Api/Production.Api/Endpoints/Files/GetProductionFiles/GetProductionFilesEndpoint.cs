using Production.Application.Features.Files.Queries.GetProductionFiles;
using BuildingBlocks.Api.Errors;

namespace Production.Api.Endpoints.Files.GetProductionFiles;

/// <summary>Files of every production task, newest first; cheap signed-in read, so the global rate limit is enough.</summary>
internal static class GetProductionFilesEndpoint
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapGet("", HandleAsync).WithName("getProductionFiles")
            .WithSummary("Files of every production task, newest first, found by file name or task number")
            .WithDescription("Page production-files («Файли виробничих завдань»). type=image (pictures) or type=document (everything else); search words match the file name, a word like «Ц-00012» or «12» also matches the task number. Read-only.")
            .Produces<ProductionFilesPageResponse>().ProducesProblem(StatusCodes.Status400BadRequest);

    private static async Task<IResult> HandleAsync([FromServices] ISender sender, string? search = null,
        string? type = null, int page = 1, int pageSize = 50, CancellationToken cancellationToken = default) =>
        (await sender.Send(new GetProductionFilesQuery(search, type, page, pageSize), cancellationToken)).ToHttpResult();
}
