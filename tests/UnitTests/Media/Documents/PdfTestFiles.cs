using UglyToad.PdfPig.Content;
using UglyToad.PdfPig.Writer;

namespace UnitTests.Media.Documents;

/// <summary>Small PDF files made in memory for the passport tests (CAT-020).</summary>
internal static class PdfTestFiles
{
    public static byte[] WithPages(int pages)
    {
        var builder = new PdfDocumentBuilder();
        for (var page = 0; page < pages; page++) builder.AddPage(PageSize.A4);
        return builder.Build();
    }

    /// <summary>Starts like a PDF, but nothing after the header can be read.</summary>
    public static byte[] Damaged { get; } = "%PDF-1.7\nthis is not a pdf body"u8.ToArray();
}
