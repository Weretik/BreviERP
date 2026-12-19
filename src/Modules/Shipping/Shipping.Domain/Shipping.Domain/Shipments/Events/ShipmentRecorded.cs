using BuildingBlocks.Domain.Events;

namespace Shipping.Domain.Shipments.Events;

/// <summary>
/// A person added, changed or removed a shipment (SHP-001 R-04); the module's save turns it into «Журнал дій» in the
/// same transaction. <paramref name="Before"/> is set for a change.
/// </summary>
public sealed record ShipmentRecorded(ShipmentId ShipmentId, ShipmentChange Kind, ShipmentSnapshot After,
    ShipmentSnapshot? Before = null) : IDomainEvent;
