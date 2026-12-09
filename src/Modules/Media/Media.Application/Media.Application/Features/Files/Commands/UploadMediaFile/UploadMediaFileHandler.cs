using Media.Domain.Folders;
using Media.Application.Abstractions;
using Media.Domain;
using Media.Domain.Files;
using Media.Application.Features.Files.Shared;
using Media.Application.Features.Files.Shared.Images;
using Media.Application.Features.Folders.Shared;
using BuildingBlocks.Application;

namespace Media.Application.Features.Files.Commands.UploadMediaFile;

public sealed class UploadMediaFileHandler(
    IMediaDbContext db,
    IMediaStorage storage,
    MediaImagePreparer images,
    IMediaDocumentReader documents,
    IMediaUsageReader usages,
    MediaUploadSettings settings,
    TimeProvider clock,
    ILogger<UploadMediaFileHandler> logger)
    : ICommandHandler<UploadMediaFileCommand, Result<UploadedMediaFileResponse>>
{
    public async ValueTask<Result<UploadedMediaFileResponse>> Handle(UploadMediaFileCommand command, CancellationToken cancellationToken)
    {
        if (command.FolderId is { } folderId && !await db.Folders.AnyAsync(x => x.Id == new MediaFolderId(folderId), cancellationToken))
            return Result<UploadedMediaFileResponse>.NotFound(FileMessages.FolderNotFound);
        var sourceKey = string.IsNullOrWhiteSpace(command.SourceKey) ? null : command.SourceKey.Trim();
        if (sourceKey is not null && await db.Files.AnyAsync(x => x.SourceKey == sourceKey, cancellationToken))
            return Result<UploadedMediaFileResponse>.Conflict(FileMessages.SourceAlreadyImported);

        // The name is checked before the CDN upload, so a rejected name leaves no file behind.
        var name = MediaNames.Normalize(command.DisplayName, MediaFile.FileNameMaxLength, "fileName");
        if (name.IsFailure) return name.Error!.ToResult<UploadedMediaFileResponse>();

        var targetFolderId = command.FolderId;
        if (targetFolderId is null && command.IsDocument)
        {
            var passports = await MediaFolderPaths.EnsureAsync(db, MediaFolderPaths.Passports, clock, cancellationToken);
            // The folder name is a valid constant, so a failure here is a bug, not an input error.
            if (!passports.IsSuccess) throw new InvalidOperationException("The passport folder could not be made.");
            targetFolderId = passports.Value;
        }

        // A PDF uploaded again under the same name replaces the stored one, so its links stay (CAT-020 R-14).
        var existing = command.IsDocument && targetFolderId is { } documentFolder
            ? await SameNameDocument.FindAsync(db, usages, new MediaFolderId(documentFolder), name.Value, cancellationToken)
            : null;

        var content = await ReadAllAsync(command.Content, cancellationToken);
        var storageKey = $"/{settings.BaseFolder.Trim().Trim('/')}/{Guid.NewGuid():N}{UploadMediaFileCommand.Extensions[command.ContentType]}";
        string publicUrl;
        using (var original = new MemoryStream(content, writable: false))
            publicUrl = await storage.UploadAsync(original, storageKey, command.ContentType, cancellationToken);

        var now = clock.GetUtcNow();
        var pageCount = command.IsDocument ? CountPages(content, command.DisplayName) : null;
        if (existing is not null)
            return await ReplaceAsync(existing, command, storageKey, publicUrl, pageCount, now, cancellationToken);

        var file = MediaFile.Create(
            name.Value,
            targetFolderId is { } folder ? new MediaFolderId(folder) : null,
            command.ContentType,
            command.SizeInBytes,
            storage.ProviderName,
            storageKey,
            publicUrl,
            now,
            sourceKey,
            command.IsDocument ? MediaFileKind.Document : MediaFileKind.Photo,
            pageCount).Value;
        var image = command.IsDocument ? null : await TryPrepareAsync(content, command.DisplayName, cancellationToken);
        if (image is not null)
            file.SetImage(image.Width, image.Height, image.ThumbnailStorageKey, image.ThumbnailUrl, now);

        db.Files.Add(file);
        await SaveOrCleanUpAsync(cancellationToken, storageKey, image?.ThumbnailStorageKey);
        return Result.Success(new UploadedMediaFileResponse(MediaFileResponse.From(file), replaced: false));
    }

    /// <summary>The old CDN object goes only after the save; a failed delete leaves an orphan and a warning, not an error.</summary>
    private async Task<Result<UploadedMediaFileResponse>> ReplaceAsync(MediaFile file, UploadMediaFileCommand command,
        string storageKey, string publicUrl, int? pageCount, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var oldKey = file.StorageKey;
        var replaced = file.ReplaceContent(command.ContentType, command.SizeInBytes, storage.ProviderName, storageKey,
            publicUrl, pageCount, now);
        if (replaced.IsFailure)
        {
            await TryDeleteAsync(storageKey);
            return replaced.Error!.ToResult<UploadedMediaFileResponse>();
        }

        await SaveOrCleanUpAsync(cancellationToken, storageKey);
        if (oldKey != storageKey) await TryDeleteAsync(oldKey);
        return Result.Success(new UploadedMediaFileResponse(MediaFileResponse.From(file), replaced: true));
    }

    private async Task SaveOrCleanUpAsync(CancellationToken cancellationToken, params string?[] uploadedKeys)
    {
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch
        {
            // The CDN already has the files; remove them so they do not stay without a library row.
            foreach (var key in uploadedKeys)
                if (key is not null) await TryDeleteAsync(key);
            throw;
        }
    }

    /// <summary>A preview failure never blocks the upload: the photo stays unprocessed and the nightly backfill retries it.</summary>
    private async Task<PreparedMediaImage?> TryPrepareAsync(byte[] content, string name, CancellationToken cancellationToken)
    {
        try
        {
            return await images.PrepareAsync(content, cancellationToken);
        }
        catch (Exception error) when (error is not OperationCanceledException)
        {
            logger.LogWarning(error, "Preview for «{Name}» was not made; the nightly sync will retry", name);
            return null;
        }
    }

    /// <summary>An unreadable PDF is still stored; pdf.js counts its pages when it shows it.</summary>
    private int? CountPages(byte[] content, string name)
    {
        var pages = documents.CountPages(content);
        if (pages is null) logger.LogWarning("Pages of «{Name}» could not be counted; the PDF is stored without them", name);
        return pages;
    }

    private static async Task<byte[]> ReadAllAsync(Stream stream, CancellationToken cancellationToken)
    {
        if (stream.CanSeek) stream.Position = 0;
        using var buffer = new MemoryStream();
        await stream.CopyToAsync(buffer, cancellationToken);
        return buffer.ToArray();
    }

    private async Task TryDeleteAsync(string key)
    {
        try { await storage.DeleteAsync(key, CancellationToken.None); }
        catch (Exception cleanup) { logger.LogWarning(cleanup, "Could not remove CDN file {StorageKey}; it stays as an orphan", key); }
    }
}
