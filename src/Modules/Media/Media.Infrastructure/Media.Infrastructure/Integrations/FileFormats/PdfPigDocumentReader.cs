using Media.Application.Abstractions;
using UglyToad.PdfPig;

namespace Media.Infrastructure.Integrations.FileFormats;

/// <summary>Counts the pages of a PDF with PdfPig (Apache-2.0, pure .NET), without reading page content.</summary>
internal sealed class PdfPigDocumentReader(ILogger<PdfPigDocumentReader> logger) : IMediaDocumentReader
{
    public int? CountPages(byte[] content)
    {
        try
        {
            using var document = PdfDocument.Open(content);
            return document.NumberOfPages > 0 ? document.NumberOfPages : null;
        }
        catch (Exception error)
        {
            logger.LogWarning("PDF pages could not be counted: {ErrorType}: {Reason}", error.GetType().Name, error.Message);
            return null;
        }
    }
}
