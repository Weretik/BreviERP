namespace Shipping.Domain.Shipments.Events;

/// <summary>What a person did to a shipment, for «Журнал дій». Status updates from Nova Poshta are not a person's action.</summary>
public enum ShipmentChange
{
    Added = 1,
    Changed = 2,
    Removed = 3
}
