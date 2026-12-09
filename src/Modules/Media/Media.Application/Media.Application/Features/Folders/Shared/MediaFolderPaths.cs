using Media.Application.Abstractions;
using Media.Domain;
using Media.Domain.Folders;

namespace Media.Application.Features.Folders.Shared;

/// <summary>Finds a folder by its path of names from the library root, creating the missing folders on the way.</summary>
internal static class MediaFolderPaths
{
    /// <summary>The system folder of PDF passports of sewing models (CAT-020); a PDF uploaded without a folder lands here.</summary>
    public static IReadOnlyList<string> Passports { get; } = ["Паспорти моделей"];

    public static async Task<Result<int>> EnsureAsync(IMediaDbContext db, IReadOnlyList<string> names, TimeProvider clock,
        CancellationToken cancellationToken)
    {
        MediaFolderId? parentId = null;
        foreach (var raw in names)
        {
            var normalized = MediaNames.Normalize(raw, MediaFolder.NameMaxLength);
            if (normalized.IsFailure) return normalized.Error!.ToResult<int>();
            var name = normalized.Value;
            // Siblings are compared in memory: folders are few, and Cyrillic case must match on every database.
            var siblings = await db.Folders.Where(x => x.ParentId == parentId).ToListAsync(cancellationToken);
            var existing = siblings.FirstOrDefault(x => string.Equals(x.Name, name, StringComparison.OrdinalIgnoreCase));
            if (existing is null)
            {
                existing = MediaFolder.CreateForPath(name, parentId, clock.GetUtcNow()).Value;
                db.Folders.Add(existing);
                await db.SaveChangesAsync(cancellationToken);
            }

            parentId = existing.Id;
        }

        return Result.Success(parentId!.Value.Value);
    }
}
