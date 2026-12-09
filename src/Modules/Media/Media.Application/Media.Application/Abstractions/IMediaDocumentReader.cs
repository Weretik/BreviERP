namespace Media.Application.Abstractions;

/// <summary>Reads PDF documents of the library (CAT-020).</summary>
public interface IMediaDocumentReader
{
    /// <summary>Pages of the PDF; null when the file cannot be read (damaged or encrypted).</summary>
    int? CountPages(byte[] content);
}
