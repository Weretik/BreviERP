using Ardalis.Result;
using BuildingBlocks.Domain.Events;
using Media.Application.Features.Activity.EventHandlers;
using Media.Application.Features.Files.Commands.UploadMediaFile;
using Media.Application.Features.Files.Queries.GetMediaFileContent;
using Media.Application.Features.Files.Queries.SearchMediaFiles;
using Media.Application.Features.Files.Shared;
using Media.Application.Features.Files.Shared.Images;
using Media.Application.Features.Folders.Queries.GetMediaFolders;
using Media.Domain.Files;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace UnitTests.Media.Documents;

/// <summary>PDF documents in the library: upload, page count, kind filter, content stream (CAT-020 R-01–R-04).</summary>
public sealed class MediaDocumentTests
{
    private const string Pdf = UploadMediaFileCommand.PdfContentType;

    [Test]
    public async Task Pdf_upload_becomes_a_document_with_its_page_count_and_no_preview()
    {
        using var media = new MediaTestHarness();

        var file = await media.UploadAsync("ВЕРДЕ 246-247 — паспорт моделі.pdf", null, PdfTestFiles.WithPages(3), Pdf);

        var stored = await media.Db.Files.SingleAsync();
        Assert.Multiple(() =>
        {
            Assert.That(file.Kind, Is.EqualTo(MediaFileKindNames.Document));
            Assert.That(file.PageCount, Is.EqualTo(3));
            Assert.That(file.ContentUrl, Is.EqualTo($"/api/media/files/{file.Id}/content"));
            Assert.That(file.ThumbnailUrl, Is.Null);
            Assert.That(stored.Kind, Is.EqualTo(MediaFileKind.Document));
            Assert.That(stored.StorageKey, Does.EndWith(".pdf"));
            Assert.That(media.Storage.Files.Keys, Has.None.StartsWith("/library/thumbs"));
        });
    }

    [Test]
    public async Task Pdf_without_a_folder_goes_to_the_passport_folder_made_once()
    {
        using var media = new MediaTestHarness();

        var first = await media.UploadAsync("a.pdf", null, PdfTestFiles.WithPages(1), Pdf);
        var second = await media.UploadAsync("b.pdf", null, PdfTestFiles.WithPages(1), Pdf);
        var photo = await media.UploadAsync("c.jpg", null);
        var folders = (await new GetMediaFoldersHandler(media.Db).Handle(new GetMediaFoldersQuery(), CancellationToken.None)).Value;

        Assert.Multiple(() =>
        {
            Assert.That(folders.Select(x => x.Name), Is.EqualTo(new[] { "Паспорти моделей" }));
            Assert.That(first.FolderId, Is.EqualTo(folders[0].Id));
            Assert.That(second.FolderId, Is.EqualTo(folders[0].Id));
            Assert.That(photo.FolderId, Is.Null, "a photo without a folder stays in the root");
        });
    }

    [Test]
    public async Task Unreadable_pdf_is_stored_without_a_page_count()
    {
        using var media = new MediaTestHarness();

        var file = await media.UploadAsync("broken.pdf", null, PdfTestFiles.Damaged, Pdf);

        Assert.Multiple(() =>
        {
            Assert.That(file.Kind, Is.EqualTo(MediaFileKindNames.Document));
            Assert.That(file.PageCount, Is.Null);
        });
    }

    [Test]
    public async Task Upload_checks_the_pdf_signature_and_its_own_size_limit()
    {
        using var media = new MediaTestHarness();
        var validator = new UploadMediaFileValidator(media.Settings);
        var pdf = PdfTestFiles.WithPages(1);
        var big = media.Settings.MaxFileSizeBytes + 1;

        var valid = await Validate(pdf, "a.pdf", Pdf, pdf.Length);
        var fake = await Validate(MediaTestHarness.Jpeg, "a.pdf", Pdf, MediaTestHarness.Jpeg.Length);
        var largePdf = await Validate(pdf, "a.pdf", Pdf, big);
        var largePhoto = await Validate(MediaTestHarness.Jpeg, "a.jpg", "image/jpeg", big);
        var tooLargePdf = await Validate(pdf, "a.pdf", Pdf, media.Settings.MaxDocumentSizeBytes + 1);

        Assert.Multiple(() =>
        {
            Assert.That(valid.IsValid, Is.True);
            Assert.That(fake.IsValid, Is.False, "JPEG bytes declared as PDF");
            Assert.That(largePdf.IsValid, Is.True, "a PDF has the 20 MB limit, not the photo limit");
            Assert.That(largePhoto.IsValid, Is.False);
            Assert.That(tooLargePdf.Errors.Single().ErrorMessage, Is.EqualTo("PDF має бути не більше 20 МБ."));
        });

        async Task<FluentValidation.Results.ValidationResult> Validate(byte[] bytes, string name, string type, long size)
        {
            await using var stream = new MemoryStream(bytes);
            return await validator.ValidateAsync(new UploadMediaFileCommand(stream, name, type, size, null));
        }
    }

    [Test]
    public async Task Search_shows_photos_by_default_and_documents_on_request()
    {
        using var media = new MediaTestHarness();
        await media.UploadAsync("coat.jpg", null);
        await media.UploadAsync("passport.pdf", null, PdfTestFiles.WithPages(2), Pdf);
        var handler = new SearchMediaFilesHandler(media.Db);

        var photos = await handler.Handle(new SearchMediaFilesQuery(null, true, null, 1, 48), CancellationToken.None);
        var documents = await handler.Handle(
            new SearchMediaFilesQuery(null, true, null, 1, 48, MediaFileKind.Document), CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(photos.Value.Items.Select(x => x.FileName), Is.EqualTo(new[] { "coat.jpg" }));
            Assert.That(documents.Value.Items.Select(x => x.FileName), Is.EqualTo(new[] { "passport.pdf" }));
            Assert.That(documents.Value.Items.Single().PageCount, Is.EqualTo(2));
        });
    }

    [Test]
    public async Task Content_streams_a_document_and_refuses_a_photo()
    {
        using var media = new MediaTestHarness();
        var bytes = PdfTestFiles.WithPages(1);
        var pdf = await media.UploadAsync("passport.pdf", null, bytes, Pdf);
        var photo = await media.UploadAsync("coat.jpg", null);
        var handler = new GetMediaFileContentHandler(media.Db, media.Storage);

        var content = await handler.Handle(new GetMediaFileContentQuery(pdf.Id), CancellationToken.None);
        var refused = await handler.Handle(new GetMediaFileContentQuery(photo.Id), CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(content.Value.Content, Is.EqualTo(bytes));
            Assert.That(content.Value.ContentType, Is.EqualTo(Pdf));
            Assert.That(refused.Status, Is.EqualTo(ResultStatus.NotFound));
        });
    }

    [Test]
    public async Task Preview_backfill_skips_documents()
    {
        using var media = new MediaTestHarness();
        await media.UploadAsync("passport.pdf", null, PdfTestFiles.WithPages(1), Pdf);
        var backfill = new MediaImageBackfill(media.Db, media.Storage, media.Images, media.Time,
            NullLogger<MediaImageBackfill>.Instance);

        var report = await backfill.RunAsync(10, CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(report.Processed + report.Failed, Is.Zero);
            Assert.That(report.Remaining, Is.Zero);
        });
    }

    [Test]
    public void Uploaded_document_reads_as_a_document_in_the_journal()
    {
        var document = MediaFile.Create("a.pdf", null, Pdf, 10, "fake", "/a.pdf", "https://x/a.pdf", DateTimeOffset.UtcNow,
            null, MediaFileKind.Document, 1).Value;

        var entry = new MediaFileActivity().Describe(((IHasDomainEvents)document).DomainEvents.Single());

        Assert.That(entry!.SubjectTypeTitle, Is.EqualTo("Документ"));
    }

    [Test]
    public void Only_a_document_has_a_page_count_and_a_document_has_no_image()
    {
        var now = DateTimeOffset.UtcNow;
        var document = MediaFile.Create("a.pdf", null, Pdf, 10, "fake", "/a.pdf", "https://x/a.pdf", now, null,
            MediaFileKind.Document, 2).Value;

        Assert.Multiple(() =>
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => MediaFile.Create("a.jpg", null, "image/jpeg", 10, "fake",
                "/a.jpg", "https://x/a.jpg", now, null, MediaFileKind.Photo, 2));
            Assert.Throws<InvalidOperationException>(() => document.SetImage(10, 10, null, null, now));
        });
    }
}
