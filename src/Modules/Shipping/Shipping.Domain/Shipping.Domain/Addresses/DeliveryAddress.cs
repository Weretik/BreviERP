using BuildingBlocks.Domain;
using Shipping.Domain.Addresses.Content;

namespace Shipping.Domain.Addresses;

/// <summary>
/// One delivery address of a client, a part of <see cref="AddressBook"/>: it changes only through the book, which keeps
/// exactly one address the default (SHP-001 R-01, R-02).
/// </summary>
public sealed class DeliveryAddress
{
    private DeliveryAddress()
    {
    }

    internal DeliveryAddress(DeliveryAddressId id, AddressContent content, RequestKey? request, DateTimeOffset now)
    {
        Id = id;
        Content = content;
        RequestId = request?.Id;
        RequestHash = request?.Hash;
        CreatedAt = now;
        UpdatedAt = now;
    }

    public DeliveryAddressId Id { get; private set; }
    public AddressContent Content { get; private set; }
    public bool IsDefault { get; private set; }

    /// <summary>The <c>requestId</c> of «Додати адресу» that made it; unique among addresses (idempotency rules 2).</summary>
    public Guid? RequestId { get; private set; }

    /// <summary>SHA-256 of that request without its id: the same id with other data is a conflict.</summary>
    public string? RequestHash { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }

    internal bool Change(AddressContent content, DateTimeOffset now)
    {
        if (Content == content) return false;
        Content = content;
        UpdatedAt = now;
        return true;
    }

    internal void SetDefault(bool value) => IsDefault = value;
}
