using Media.Infrastructure.Integrations.FileFormats;
using Microsoft.Extensions.Logging.Abstractions;

namespace UnitTests.Media.Documents;

public sealed class PdfPigDocumentReaderTests
{
    private readonly PdfPigDocumentReader _reader = new(NullLogger<PdfPigDocumentReader>.Instance);

    [TestCase(1)]
    [TestCase(4)]
    public void Counts_the_pages_of_a_pdf(int pages) =>
        Assert.That(_reader.CountPages(PdfTestFiles.WithPages(pages)), Is.EqualTo(pages));

    [Test]
    public void Damaged_pdf_has_no_page_count() => Assert.That(_reader.CountPages(PdfTestFiles.Damaged), Is.Null);
}
