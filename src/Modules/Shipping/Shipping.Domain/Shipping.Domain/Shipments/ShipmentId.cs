namespace Shipping.Domain.Shipments;

/// <summary>Identity of <see cref="Shipment"/>; a version 7 GUID made by the code.</summary>
public readonly record struct ShipmentId(Guid Value)
{
    public static ShipmentId New(DateTimeOffset now) => new(Guid.CreateVersion7(now));
}
