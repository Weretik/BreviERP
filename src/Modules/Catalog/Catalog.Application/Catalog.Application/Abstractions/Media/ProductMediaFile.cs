namespace Catalog.Application.Abstractions.Media;

/// <param name="ThumbnailUrl">Small preview; null when the library has none, then the full photo is shown.</param>
/// <param name="IsDocument">A PDF document, the only kind a model passport may be (CAT-020).</param>
/// <param name="PageCount">Pages of a document; null when unknown.</param>
/// <param name="ContentUrl">API path that streams a document's bytes for pdf.js; null for photos.</param>
public sealed record ProductMediaFile(
    int Id,
    string FileName,
    string PublicUrl,
    string? ThumbnailUrl,
    bool IsDocument = false,
    int? PageCount = null,
    string? ContentUrl = null);
