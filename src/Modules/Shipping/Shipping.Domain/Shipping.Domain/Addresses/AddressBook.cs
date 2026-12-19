using BuildingBlocks.Domain;
using BuildingBlocks.Domain.Entity;
using BuildingBlocks.Domain.Events;
using BuildingBlocks.Domain.Identifiers.People;
using Shipping.Domain.Addresses.Content;
using Shipping.Domain.Addresses.Events;

namespace Shipping.Domain.Addresses;

/// <summary>
/// The delivery addresses of one client (SHP-001 R-01, R-02): the aggregate root, one per client. Addresses are added,
/// changed and removed only here, so the rule «exactly one default address while there is any» holds in one place: the
/// first address becomes the default; removing the default makes the newest remaining one the default. Every change
/// raises <see cref="Version"/>, so two people editing one client's addresses at once cannot both win.
/// </summary>
public sealed class AddressBook : DomainEventSource, IAggregateRoot
{
    public const int MaxAddresses = 20;

    private readonly List<DeliveryAddress> _addresses = [];

    private AddressBook()
    {
    }

    private AddressBook(AddressBookId id, CustomerId customerId, DateTimeOffset now)
    {
        Id = id;
        CustomerId = customerId;
        CreatedAt = now;
        UpdatedAt = now;
    }

    public AddressBookId Id { get; private set; }

    /// <summary>The client of «Контрагенти» (internal id, no foreign key across schemas); unique among books.</summary>
    public CustomerId CustomerId { get; private set; }

    public IReadOnlyList<DeliveryAddress> Addresses => _addresses;
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }
    public int Version { get; private set; }

    public static AddressBook Create(CustomerId customerId, DateTimeOffset now) =>
        new(AddressBookId.New(now), customerId, now);

    /// <summary>«Додати адресу»: up to <see cref="MaxAddresses"/>; the first one becomes the default.</summary>
    public DomainResult<DeliveryAddress> Add(AddressContent content, RequestKey? request, DateTimeOffset now)
    {
        if (_addresses.Count >= MaxAddresses) return AddressBookErrors.TooMany;
        var address = new DeliveryAddress(DeliveryAddressId.New(now), content, request, now);
        address.SetDefault(_addresses.Count == 0);
        _addresses.Add(address);
        Touch(now);
        Raise(new DeliveryAddressRecorded(CustomerId, address.Id, AddressChange.Added, content));
        return address;
    }

    /// <summary>A change of an address; false when nothing differs.</summary>
    public DomainResult<bool> Change(DeliveryAddressId id, AddressContent content, DateTimeOffset now)
    {
        if (Find(id) is not { } address) return AddressBookErrors.NotFound;
        var before = address.Content;
        if (!address.Change(content, now)) return false;
        Touch(now);
        Raise(new DeliveryAddressRecorded(CustomerId, id, AddressChange.Changed, content, before));
        return true;
    }

    /// <summary>Makes the address the only default one; false when it already is.</summary>
    public DomainResult<bool> MakeDefault(DeliveryAddressId id, DateTimeOffset now)
    {
        if (Find(id) is not { } address) return AddressBookErrors.NotFound;
        if (address.IsDefault) return false;
        foreach (var other in _addresses) other.SetDefault(ReferenceEquals(other, address));
        Touch(now);
        Raise(new DeliveryAddressRecorded(CustomerId, id, AddressChange.MadeDefault, address.Content));
        return true;
    }

    /// <summary>Removes the address; when it was the default, the newest remaining address becomes the default.</summary>
    public DomainResult Remove(DeliveryAddressId id, DateTimeOffset now)
    {
        if (Find(id) is not { } address) return AddressBookErrors.NotFound;
        _addresses.Remove(address);
        if (address.IsDefault && _addresses.Count > 0)
            _addresses.OrderByDescending(x => x.CreatedAt).ThenByDescending(x => x.Id.Value).First().SetDefault(true);
        Touch(now);
        Raise(new DeliveryAddressRecorded(CustomerId, id, AddressChange.Removed, address.Content));
        return DomainResult.Success();
    }

    public DeliveryAddress? Find(DeliveryAddressId id) => _addresses.FirstOrDefault(x => x.Id == id);

    private void Touch(DateTimeOffset now)
    {
        UpdatedAt = now;
        Version++;
    }
}
