namespace Shipping.Application.Features.Tracking.Commands.SyncShipmentStatuses;

/// <summary>
/// One run of «Статуси Нової пошти» (SHP-001 R-07): up to <paramref name="Limit"/> shipments that are not final and were
/// sent within <see cref="Shipment.TrackingDays"/> days, the longest unchecked first; one save.
/// </summary>
public sealed record SyncShipmentStatusesCommand(int Limit = SyncShipmentStatusesCommand.DefaultLimit)
    : ICommand<Result<SyncShipmentStatusesResponse>>
{
    public const int DefaultLimit = 1000;
    public const int MaxLimit = 5000;
}
