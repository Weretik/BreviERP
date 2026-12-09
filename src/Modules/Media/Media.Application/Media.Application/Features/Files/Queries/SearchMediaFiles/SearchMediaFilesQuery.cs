using Media.Application.Features.Files.Shared;
using Media.Domain.Files;

namespace Media.Application.Features.Files.Queries.SearchMediaFiles;

/// <param name="FolderId">Null searches the whole library.</param>
/// <param name="IncludeSubfolders">With a folder: also its subfolders.</param>
/// <param name="Search">Part of the photo name, case-insensitive.</param>
/// <param name="Kind">Photos (the «Фото» page) or documents (the tab «Паспорти моделей», CAT-020).</param>
public sealed record SearchMediaFilesQuery(int? FolderId, bool IncludeSubfolders, string? Search, int Page, int PageSize,
    MediaFileKind Kind = MediaFileKind.Photo)
    : IQuery<Result<MediaFilePage>>
{
    public const int MaxPageSize = 100;
}
