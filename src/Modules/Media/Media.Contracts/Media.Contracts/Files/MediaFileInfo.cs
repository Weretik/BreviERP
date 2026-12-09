namespace Media.Contracts.Files;

/// <summary>A photo or PDF document of the «Фото» library as other modules see it.</summary>
/// <param name="IsDocument">True for a PDF document (a model passport, CAT-020).</param>
/// <param name="PageCount">Pages of a document; null for photos and for a PDF whose pages could not be counted.</param>
/// <param name="ContentUrl">API path that streams a document's bytes for pdf.js; null for photos.</param>
public sealed record MediaFileInfo(
    int Id,
    string FileName,
    string PublicUrl,
    string? ThumbnailUrl,
    int? Width,
    int? Height,
    bool IsDocument = false,
    int? PageCount = null,
    string? ContentUrl = null);
