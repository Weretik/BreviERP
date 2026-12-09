using BuildingBlocks.Domain.Identifiers.Products;
using Media.Application.Abstractions;
using Media.Domain.Files;
using Media.Domain.Folders;

namespace Media.Application.Features.Files.Commands.UploadMediaFile;

/// <summary>
/// Finds the document a PDF upload replaces (CAT-020 R-14): one in the same folder whose name equals the normalized
/// name, ignoring case. When earlier uploads left several, the one a product uses wins, else the lowest id. Two
/// parallel uploads of one name may still both create a row: accepted, the admin uploads one file at a time.
/// </summary>
internal static class SameNameDocument
{
    public static async Task<MediaFile?> FindAsync(IMediaDbContext db, IMediaUsageReader usages, MediaFolderId folderId,
        string normalizedName, CancellationToken cancellationToken)
    {
        // Names are compared in memory: PostgreSQL lower() leaves Cyrillic as is under a C locale. One folder holds a
        // few hundred passports at most, so the id and name projection stays small.
        var documents = await db.Files.AsNoTracking()
            .Where(x => x.Kind == MediaFileKind.Document && x.FolderId == folderId)
            .Select(x => new { x.Id, x.FileName })
            .ToListAsync(cancellationToken);
        var matches = documents
            .Where(x => string.Equals(x.FileName, normalizedName, StringComparison.OrdinalIgnoreCase))
            .Select(x => x.Id.Value)
            .Order()
            .ToList();
        if (matches.Count == 0) return null;

        var chosen = matches[0];
        if (matches.Count > 1)
        {
            var used = (await usages.FindAsync(matches, cancellationToken)).Select(x => x.FileId).ToHashSet();
            chosen = matches.FirstOrDefault(used.Contains, matches[0]);
        }

        var id = new MediaFileId(chosen);
        return await db.Files.SingleAsync(x => x.Id == id, cancellationToken);
    }
}
