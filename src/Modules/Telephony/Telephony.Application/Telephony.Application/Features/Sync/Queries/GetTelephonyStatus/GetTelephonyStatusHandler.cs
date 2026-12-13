using Telephony.Application.Abstractions.Binotel;

namespace Telephony.Application.Features.Sync.Queries.GetTelephonyStatus;

public sealed class GetTelephonyStatusHandler(ITelephonyDbContext db, IBinotelSettings settings)
    : IQueryHandler<GetTelephonyStatusQuery, TelephonyStatusDto>
{
    public async ValueTask<TelephonyStatusDto> Handle(GetTelephonyStatusQuery query, CancellationToken cancellationToken)
    {
        var sync = await db.CallSyncs.AsNoTracking()
            .Select(x => new { x.RecentUntil, x.HistoryCursor, x.HistoryCompletedAt, x.LastRunAt, x.LastError })
            .FirstOrDefaultAsync(cancellationToken);
        var count = await db.Calls.CountAsync(cancellationToken);
        return new TelephonyStatusDto(settings.ApiConfigured, settings.WebhookConfigured, sync?.RecentUntil,
            sync?.HistoryCursor, sync?.HistoryCompletedAt is not null, sync?.LastRunAt, sync?.LastError, count);
    }
}
