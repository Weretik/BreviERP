namespace Shipping.Application.Abstractions;

/// <summary>Shipments for commands and the status task, tracked; the handler saves.</summary>
public interface IShipmentRepository
{
    Task<Shipment?> FindAsync(ShipmentId id, CancellationToken cancellationToken);

    Task<bool> WaybillTakenAsync(string waybillNumber, ShipmentId? except, CancellationToken cancellationToken);

    /// <summary>
    /// Up to <paramref name="limit"/> shipments that are not final and were sent on or after <paramref name="sentFrom"/>,
    /// the longest unchecked first (SHP-001 R-07).
    /// </summary>
    Task<IReadOnlyList<Shipment>> ListToTrackAsync(DateOnly sentFrom, int limit, CancellationToken cancellationToken);

    void Add(Shipment shipment);

    void Remove(Shipment shipment);

    void Forget(Shipment shipment);
}
