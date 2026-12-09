using Media.Domain.Files;

namespace Media.Application.Features.Files.Shared;

/// <param name="Kind">«photo» or «document» (PDF, CAT-020).</param>
/// <param name="PageCount">Pages of a document; null for photos and unreadable PDFs.</param>
public sealed record MediaFileResponse(
    int Id,
    string FileName,
    string? Alt,
    int? FolderId,
    string PublicUrl,
    string? ThumbnailUrl,
    string ContentType,
    long SizeInBytes,
    int? Width,
    int? Height,
    DateTimeOffset CreatedAt,
    string Kind,
    int? PageCount)
{
    /// <summary>The document's bytes through the API, for pdf.js; null for photos, which load from the CDN.</summary>
    public string? ContentUrl => Kind == MediaFileKindNames.Document ? MediaFileKindNames.ContentPath(Id) : null;

    public static Expression<Func<MediaFile, MediaFileResponse>> Projection { get; } = x => new MediaFileResponse(
        x.Id.Value, x.FileName, x.Alt, x.FolderId == null ? null : x.FolderId.Value.Value, x.PublicUrl, x.ThumbnailUrl, x.ContentType, x.SizeInBytes, x.Width, x.Height, x.CreatedAt,
        x.Kind == MediaFileKind.Document ? MediaFileKindNames.Document : MediaFileKindNames.Photo, x.PageCount);

    private static readonly Func<MediaFile, MediaFileResponse> Map = Projection.Compile();

    public static MediaFileResponse From(MediaFile file) => Map(file);
}

public sealed record MediaFilePage(IReadOnlyList<MediaFileResponse> Items, int Total, int Page, int PageSize);

public sealed record MediaUsageResponse(string Area, int OwnerId, string Title);

/// <summary>A photo with the places that use it, for the side panel.</summary>
public sealed record MediaFileDetailResponse(MediaFileResponse File, IReadOnlyList<MediaUsageResponse> Usages);

public sealed record MediaFileInput(string FileName, string? Alt, int? FolderId);

public sealed record MoveMediaFilesInput(IReadOnlyList<int> FileIds, int? FolderId);
