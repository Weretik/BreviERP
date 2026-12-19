using Shipping.Application.Abstractions.NovaPoshta;

namespace Shipping.Application.Features.Tracking.Shared;

/// <summary>
/// Asks Nova Poshta about shipments in batches of <see cref="INovaPoshtaApi.MaxWaybills"/>, each with the recipient's
/// phone, and applies the answers (SHP-001 R-05, R-07). Stops at the first failed batch and keeps what was applied; the
/// caller saves once.
/// </summary>
public static class WaybillTracker
{
    public static async Task<TrackingOutcome> ApplyAsync(INovaPoshtaApi api, IReadOnlyList<Shipment> shipments,
        DateTimeOffset now, CancellationToken cancellationToken)
    {
        int checkedCount = 0, changed = 0;
        foreach (var batch in shipments.Chunk(INovaPoshtaApi.MaxWaybills))
        {
            var read = await api.GetStatusesAsync(
                batch.Select(x => new WaybillQuery(x.WaybillNumber, x.Address.RecipientPhone)).ToList(), cancellationToken);
            if (!read.IsAvailable) return new TrackingOutcome(checkedCount, changed, read.Failure);
            foreach (var shipment in batch)
            {
                if (!read.Statuses.TryGetValue(shipment.WaybillNumber, out var status)) continue;
                checkedCount++;
                if (shipment.ApplyStatus(status, now)) changed++;
            }
        }

        return new TrackingOutcome(checkedCount, changed, null);
    }
}
