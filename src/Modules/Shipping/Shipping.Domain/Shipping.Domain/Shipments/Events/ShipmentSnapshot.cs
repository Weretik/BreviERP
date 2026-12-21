using Shipping.Domain.Addresses.Content;

namespace Shipping.Domain.Shipments.Events;

/// <summary>The values of a shipment a person sees and changes, for the journal's «було → стало».</summary>
public sealed record ShipmentSnapshot(string WaybillNumber, ShipmentDetails Details, AddressContent Address,
    string? LegalEntity = null);
