namespace Catalog.Contracts.Products;

/// <summary>A model passport: a PDF of the Media library.</summary>
/// <param name="PublicUrl">The CDN address (no CORS headers, so not readable by pdf.js from another origin).</param>
/// <param name="ContentUrl">API path that streams the bytes for pdf.js (needs the «Фото» page view right).</param>
/// <param name="PageCount">Pages; null when the PDF could not be counted on upload.</param>
public sealed record ProductPassport(int ProductId, int MediaFileId, string FileName, string PublicUrl, string ContentUrl,
    int? PageCount);
