namespace Media.Application.Features.Files.Queries.GetMediaFileContent;

/// <summary>
/// The bytes of a library document (PDF) through the API, so the Admin renders it with pdf.js: the CDN sends no CORS
/// headers (CAT-020). Photos are not served here; they load from their CDN URL.
/// </summary>
public sealed record GetMediaFileContentQuery(int Id) : IQuery<Result<MediaFileContent>>;

public sealed record MediaFileContent(byte[] Content, string ContentType, string FileName);
