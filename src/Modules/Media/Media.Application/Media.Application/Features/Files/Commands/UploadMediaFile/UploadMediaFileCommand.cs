using Media.Application.Features.Files.Shared;

namespace Media.Application.Features.Files.Commands.UploadMediaFile;

/// <summary>
/// Uploads one photo or PDF document to the CDN and adds it to the folder (null = library root; for a PDF the folder
/// «Паспорти моделей», CAT-020). <paramref name="SourceKey"/> marks an
/// imported photo (for example «old-site:catalog/a.jpg»); a second upload with the same key is a conflict.
/// </summary>
public sealed record UploadMediaFileCommand(
    Stream Content, string FileName, string ContentType, long SizeInBytes, int? FolderId, string? SourceKey = null)
    : ICommand<Result<UploadedMediaFileResponse>>
{
    /// <summary>The file name without any folder path a browser or OS may send.</summary>
    public string DisplayName => FileName is null ? string.Empty : FileName[(FileName.LastIndexOfAny(['/', '\\']) + 1)..];

    public const string PdfContentType = "application/pdf";

    /// <summary>True for a PDF, which becomes a document with a page count and no preview.</summary>
    public bool IsDocument => ContentType == PdfContentType;

    public static IReadOnlyDictionary<string, string> Extensions { get; } = new Dictionary<string, string>
    {
        ["image/jpeg"] = ".jpg",
        ["image/png"] = ".png",
        ["image/webp"] = ".webp",
        [PdfContentType] = ".pdf",
    };
}
