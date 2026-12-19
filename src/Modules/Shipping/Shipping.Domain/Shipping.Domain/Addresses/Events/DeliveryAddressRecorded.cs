using BuildingBlocks.Domain.Events;
using BuildingBlocks.Domain.Identifiers.People;
using Shipping.Domain.Addresses.Content;

namespace Shipping.Domain.Addresses.Events;

/// <summary>
/// A person added, changed, made default or removed a delivery address of a client (SHP-001 R-04); the module's save
/// turns it into «Журнал дій» in the same transaction. <paramref name="Before"/> is set for a change.
/// </summary>
public sealed record DeliveryAddressRecorded(
    CustomerId CustomerId,
    DeliveryAddressId AddressId,
    AddressChange Kind,
    AddressContent Content,
    AddressContent? Before = null) : IDomainEvent;
