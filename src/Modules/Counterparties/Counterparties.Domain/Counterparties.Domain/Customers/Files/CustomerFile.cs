using BuildingBlocks.Domain.Entity;
using BuildingBlocks.Domain.Identifiers.People;
using BuildingBlocks.Domain.Results;
using Counterparties.Domain.Customers.Identifiers;

namespace Counterparties.Domain.Customers.Files;

/// <summary>
/// A file of a client card (CP-003): any type, stored on the Brevi CDN under <see cref="StorageKey"/>. Created and
/// deleted only through the <see cref="Customer"/> root; a deleted file keeps its row for the history.
/// </summary>
public sealed class CustomerFile : BaseEntity<CustomerFileId>
{
    public const int NameMaxLength = 255;
    public const int ContentTypeMaxLength = 120;
    public const int StorageKeyMaxLength = 300;
    /// <summary>The same limit as a production task file.</summary>
    public const long MaxBytes = 100 * 1024 * 1024;

    public Guid PublicId { get; private set; } = Guid.NewGuid();
    public CustomerId CustomerId { get; private set; }
    public string Name { get; private set; } = null!;
    public string ContentType { get; private set; } = null!;
    public long Bytes { get; private set; }
    public string StorageKey { get; private set; } = null!;
    public UserId UploadedBy { get; private set; }
    public DateTimeOffset UploadedAt { get; private set; }
    public DateTimeOffset? DeletedAt { get; private set; }
    public UserId? DeletedBy { get; private set; }

    public bool IsDeleted => DeletedAt is not null;

    private CustomerFile() { }

    internal static DomainResult<CustomerFile> Create(UserId uploadedBy, string name, string contentType, long bytes,
        string storageKey, DateTimeOffset now)
    {
        if (bytes <= 0) return CustomerErrors.FileEmpty();
        if (bytes > MaxBytes) return CustomerErrors.FileTooLarge();
        var cleanName = CustomerText.Required(name, NameMaxLength, "name");
        if (cleanName.IsFailure) return cleanName.Error!;
        var cleanType = CustomerText.Required(contentType, ContentTypeMaxLength, "contentType");
        if (cleanType.IsFailure) return cleanType.Error!;
        var cleanKey = CustomerText.Required(storageKey, StorageKeyMaxLength, "storageKey");
        if (cleanKey.IsFailure) return cleanKey.Error!;
        return new CustomerFile
        {
            Name = cleanName.Value, ContentType = cleanType.Value, Bytes = bytes, StorageKey = cleanKey.Value,
            UploadedBy = uploadedBy, UploadedAt = now,
        };
    }

    internal void Delete(UserId by, DateTimeOffset now)
    {
        DeletedAt ??= now;
        DeletedBy ??= by;
    }

    internal void MoveTo(CustomerId customerId) => CustomerId = customerId;
}
