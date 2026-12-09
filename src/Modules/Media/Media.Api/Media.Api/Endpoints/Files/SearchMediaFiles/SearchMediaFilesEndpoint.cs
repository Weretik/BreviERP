using Media.Application.Features.Files.Queries.SearchMediaFiles;
using Media.Application.Features.Files.Shared;
using BuildingBlocks.Api.Errors;

namespace Media.Api.Endpoints.Files.SearchMediaFiles;

/// <summary>Photos (default) or PDF documents by name and/or folder, newest first, one page at a time.</summary>
internal static class SearchMediaFilesEndpoint
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapGet("", HandleAsync).WithName("searchMediaFiles")
            .WithSummary("Photos or documents by name and/or folder, newest first, one page at a time")
            .WithDescription("kind=photo (default, the «Фото» page) or kind=document (PDF, the tab «Паспорти моделей», CAT-020).")
            .Produces<MediaFilePage>().ProducesProblem(StatusCodes.Status400BadRequest);

    private static async Task<IResult> HandleAsync([FromServices] ISender sender, int? folderId = null, string? search = null, bool includeSubfolders = true, int page = 1, int pageSize = 48, string? kind = null, CancellationToken cancellationToken = default)
    {
        if (!MediaFileKindNames.TryParse(kind, out var fileKind))
            return ApiProblems.BadRequest("Вид файлу: photo або document.");
        return (await sender.Send(new SearchMediaFilesQuery(folderId, includeSubfolders, search, page, pageSize, fileKind),
            cancellationToken)).ToHttpResult();
    }
}
