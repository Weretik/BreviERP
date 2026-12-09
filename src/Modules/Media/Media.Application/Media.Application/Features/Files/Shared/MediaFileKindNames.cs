using Media.Domain.Files;

namespace Media.Application.Features.Files.Shared;

/// <summary>The API names of <see cref="MediaFileKind"/>: «photo» and «document».</summary>
public static class MediaFileKindNames
{
    public const string Photo = "photo";
    public const string Document = "document";

    public static string Name(MediaFileKind kind) => kind == MediaFileKind.Document ? Document : Photo;

    /// <summary>Null or empty means photo, so the «Фото» page keeps its old request.</summary>
    public static bool TryParse(string? value, out MediaFileKind kind)
    {
        kind = MediaFileKind.Photo;
        if (string.IsNullOrWhiteSpace(value) || string.Equals(value, Photo, StringComparison.OrdinalIgnoreCase)) return true;
        if (!string.Equals(value, Document, StringComparison.OrdinalIgnoreCase)) return false;
        kind = MediaFileKind.Document;
        return true;
    }

    /// <summary>Where a document's bytes are streamed from the API for pdf.js (the CDN sends no CORS headers).</summary>
    public static string ContentPath(int fileId) => $"/api/media/files/{fileId}/content";
}
