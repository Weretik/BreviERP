using BuildingBlocks.Application.Idempotency;
using Shipping.Application.Abstractions.NovaPoshta;
using Shipping.Application.Features.Shipments.Shared;
using Shipping.Application.Features.Tracking.Shared;

namespace Shipping.Application.Features.Tracking.Commands.SyncShipmentStatuses;

/// <summary>
/// Reads the shipments to track, asks Nova Poshta in batches, applies the answers, records the run on
/// <see cref="TrackingSync"/> and saves once (R-07). A failed batch keeps what was applied, saves its reason and answers
/// 503 with it. Without the key nothing runs. A repeat of the run asks again and writes only what changed.
/// </summary>
public sealed class SyncShipmentStatusesHandler(
    INovaPoshtaSettings settings,
    INovaPoshtaApi api,
    IShipmentRepository shipments,
    ITrackingSyncRepository syncs,
    IShippingDbContext db,
    TimeProvider time) : ICommandHandler<SyncShipmentStatusesCommand, Result<SyncShipmentStatusesResponse>>
{
    public const string Concurrent = "Відправки змінилися під час перевірки. Запуск буде повторено.";

    public async ValueTask<Result<SyncShipmentStatusesResponse>> Handle(SyncShipmentStatusesCommand command,
        CancellationToken cancellationToken)
    {
        if (!settings.Configured) return Result.Success(SyncShipmentStatusesResponse.NotConnected);

        var now = time.GetUtcNow();
        var sentFrom = ShipmentClock.Today(now).AddDays(-Shipment.TrackingDays);
        var tracked = await shipments.ListToTrackAsync(sentFrom, command.Limit, cancellationToken);
        var outcome = await WaybillTracker.ApplyAsync(api, tracked, now, cancellationToken);

        var sync = await syncs.GetAsync(cancellationToken);
        if (sync is null)
        {
            sync = TrackingSync.Start();
            syncs.Add(sync);
        }

        sync.Finish(now, outcome.Checked, outcome.Changed, outcome.Failure);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.IsRace())
        {
            return Result.Conflict(Concurrent);
        }

        if (outcome.Failure is not null) return Result.Unavailable(outcome.Failure);
        return Result.Success(new SyncShipmentStatusesResponse(true, tracked.Count, outcome.Checked, outcome.Changed));
    }
}
