using BuildingBlocks.Domain.Identifiers.Products;
using Catalog.Domain.Products.Enums;
using Catalog.Domain.Products.Errors;

namespace Catalog.Domain.Products;

/// <summary>
/// The passport of a sewing model (CAT-020): one PDF document of the Media library, kept by id like product photos.
/// Both methods set a target value, so a repeat changes nothing and records nothing.
/// </summary>
public partial class Product
{
    /// <summary>The PDF passport in the Media library; only a sewing model has one.</summary>
    public MediaFileId? PassportMediaFileId { get; private set; }

    /// <summary>Attaches or replaces the passport. The caller checks that the file is a library document.</summary>
    public DomainResult AttachPassport(MediaFileId mediaFileId, DateTimeOffset updatedAt)
    {
        if (mediaFileId.Value <= 0) throw new ArgumentException("A passport needs a media file.", nameof(mediaFileId));
        if (Type != ProductType.Sewing) return ProductErrors.PassportOnlyForSewing();
        if (PassportMediaFileId == mediaFileId) return DomainResult.Success();
        PassportMediaFileId = mediaFileId;
        MarkAsUpdated(updatedAt);
        return DomainResult.Success();
    }

    /// <summary>Removes the reference; the PDF stays in the library.</summary>
    public DomainResult RemovePassport(DateTimeOffset updatedAt)
    {
        if (PassportMediaFileId is null) return DomainResult.Success();
        PassportMediaFileId = null;
        MarkAsUpdated(updatedAt);
        return DomainResult.Success();
    }
}
