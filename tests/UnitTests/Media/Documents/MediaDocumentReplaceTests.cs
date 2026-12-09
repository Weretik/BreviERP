using ActivityLog.Contracts.Activity;
using BuildingBlocks.Domain.Events;
using Media.Application.Abstractions;
using Media.Application.Features.Activity.EventHandlers;
using Media.Application.Features.Files.Commands.UploadMediaFile;
using Media.Domain.Files;
using Media.Domain.Folders;
using Microsoft.EntityFrameworkCore;

namespace UnitTests.Media.Documents;

/// <summary>A PDF uploaded again under the same name in the same folder replaces the stored one (CAT-020 R-14).</summary>
public sealed class MediaDocumentReplaceTests
{
    private const string Pdf = UploadMediaFileCommand.PdfContentType;
    private const string Name = "ВЕРДЕ 246-247 — паспорт моделі.pdf";

    [Test]
    public async Task Same_name_pdf_replaces_the_content_and_keeps_the_id()
    {
        using var media = new MediaTestHarness();
        var first = await media.UploadAsync(Name, null, PdfTestFiles.WithPages(1), Pdf);
        var oldKey = (await media.Db.Files.AsNoTracking().SingleAsync()).StorageKey;
        var bytes = PdfTestFiles.WithPages(3);

        var second = await media.UploadAsync("  верде  246-247 — ПАСПОРТ моделі.pdf ", null, bytes, Pdf);

        var stored = await media.Db.Files.AsNoTracking().SingleAsync();
        Assert.Multiple(() =>
        {
            Assert.That(second.Id, Is.EqualTo(first.Id));
            Assert.That(first.Replaced, Is.False);
            Assert.That(second.Replaced, Is.True);
            Assert.That(second.PageCount, Is.EqualTo(3));
            Assert.That(second.SizeInBytes, Is.EqualTo(bytes.Length));
            Assert.That(stored.FileName, Is.EqualTo(Name), "the stored name stays as it was");
            Assert.That(stored.StorageKey, Is.Not.EqualTo(oldKey));
            Assert.That(media.Storage.Contents[stored.PublicUrl], Is.EqualTo(bytes));
            Assert.That(media.Storage.Deleted, Is.EqualTo(new[] { oldKey }), "the old CDN object goes after the save");
        });
    }

    [Test]
    public async Task Same_name_in_another_folder_or_a_photo_is_a_new_file()
    {
        using var media = new MediaTestHarness();
        var other = await media.FolderAsync("Архів");
        await media.UploadAsync(Name, null, PdfTestFiles.WithPages(1), Pdf);
        var inOther = await media.UploadAsync(Name, other, PdfTestFiles.WithPages(1), Pdf);
        await media.UploadAsync("coat.jpg", null);
        var photoAgain = await media.UploadAsync("coat.jpg", null);

        Assert.Multiple(async () =>
        {
            Assert.That(inOther.Replaced, Is.False);
            Assert.That(photoAgain.Replaced, Is.False);
            Assert.That(await media.Db.Files.CountAsync(), Is.EqualTo(4));
            Assert.That(media.Storage.Deleted, Is.Empty);
        });
    }

    [Test]
    public async Task Among_duplicates_the_used_one_is_replaced_else_the_lowest_id()
    {
        using var media = new MediaTestHarness();
        var first = await media.UploadAsync(Name, null, PdfTestFiles.WithPages(1), Pdf);
        var folder = new MediaFolderId(first.FolderId!.Value);
        var duplicate = await AddDuplicateAsync(media, folder);
        media.Usages.Usages.Add(new MediaUsage(duplicate, "Паспорти моделей", 7, "ВЕРДЕ"));

        var used = await media.UploadAsync(Name, null, PdfTestFiles.WithPages(2), Pdf);
        media.Usages.Usages.Clear();
        var lowest = await media.UploadAsync(Name, null, PdfTestFiles.WithPages(4), Pdf);

        Assert.Multiple(() =>
        {
            Assert.That(used.Id, Is.EqualTo(duplicate));
            Assert.That(lowest.Id, Is.EqualTo(first.Id));
        });
    }

    [Test]
    public async Task A_failed_delete_of_the_old_object_does_not_fail_the_upload()
    {
        using var media = new MediaTestHarness();
        var first = await media.UploadAsync(Name, null, PdfTestFiles.WithPages(1), Pdf);
        media.Storage.FailDeletes = true;

        var second = await media.UploadAsync(Name, null, PdfTestFiles.WithPages(2), Pdf);

        Assert.Multiple(() =>
        {
            Assert.That(second.Id, Is.EqualTo(first.Id));
            Assert.That(second.PageCount, Is.EqualTo(2));
        });
    }

    [Test]
    public void Replacing_reads_as_a_change_in_the_journal_and_a_photo_cannot_be_replaced()
    {
        var now = DateTimeOffset.UtcNow;
        var document = MediaFile.Create("a.pdf", null, Pdf, 10, "fake", "/a.pdf", "https://x/a.pdf", now, null,
            MediaFileKind.Document, 1).Value;
        ((IHasDomainEvents)document).ClearDomainEvents();
        var photo = MediaFile.Create("a.jpg", null, "image/jpeg", 10, "fake", "/a.jpg", "https://x/a.jpg", now).Value;

        var replaced = document.ReplaceContent(Pdf, 20, "fake", "/b.pdf", "https://x/b.pdf", 2, now);
        var refused = photo.ReplaceContent("image/jpeg", 20, "fake", "/b.jpg", "https://x/b.jpg", null, now);
        var entry = new MediaFileActivity().Describe(((IHasDomainEvents)document).DomainEvents.Single());

        Assert.Multiple(() =>
        {
            Assert.That(replaced.IsSuccess, Is.True);
            Assert.That((document.StorageKey, document.PublicUrl, document.SizeInBytes, document.PageCount),
                Is.EqualTo(("/b.pdf", "https://x/b.pdf", 20L, (int?)2)));
            Assert.That(refused.IsFailure, Is.True);
            Assert.That(photo.StorageKey, Is.EqualTo("/a.jpg"));
            Assert.That(entry!.Action, Is.EqualTo(ActivityActions.Changed));
            Assert.That(entry.Summary, Is.EqualTo("Замінено файл"));
        });
    }

    /// <summary>A second row with the same name, as the first partial runs left in production.</summary>
    private static async Task<int> AddDuplicateAsync(MediaTestHarness media, MediaFolderId folder)
    {
        var file = MediaFile.Create(Name, folder, Pdf, 10, "fake", "/dup.pdf", "https://cdn.example.test/dup.pdf",
            media.Time.GetUtcNow(), null, MediaFileKind.Document, 1).Value;
        media.Db.Files.Add(file);
        await media.Db.SaveChangesAsync();
        return file.Id.Value;
    }
}
