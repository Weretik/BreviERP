using BuildingBlocks.Application.Idempotency;
using Telephony.Application.Abstractions.Binotel;
using Telephony.Application.Features.Calls.Shared;

namespace Telephony.Application.Features.Calls.Commands.SyncBinotelCalls;

/// <summary>
/// Plans windows from <see cref="CallSync"/>, reads them from Binotel in order and stops at the first failure, upserts
/// every call read, moves the cursors only over the windows read, and saves once (TEL-001 R-04). A failure keeps what was
/// read, saves its reason on the sync row and answers 503 with it. Without key and secret nothing runs.
/// </summary>
public sealed class SyncBinotelCallsHandler(
    IBinotelSettings settings,
    IBinotelApi binotel,
    ICallRepository calls,
    ICallSyncRepository syncs,
    ITelephonyDbContext db,
    TimeProvider time) : ICommandHandler<SyncBinotelCallsCommand, Result<SyncBinotelCallsResponse>>
{
    public const string Concurrent = "Дзвінки змінилися під час завантаження. Крок буде повторено.";

    public async ValueTask<Result<SyncBinotelCallsResponse>> Handle(SyncBinotelCallsCommand command,
        CancellationToken cancellationToken)
    {
        if (!settings.ApiConfigured) return Result.Success(SyncBinotelCallsResponse.NotConnected);

        var now = time.GetUtcNow();
        var sync = await syncs.GetAsync(cancellationToken);
        if (sync is null)
        {
            sync = CallSync.Start(now);
            syncs.Add(sync);
        }

        var read = new List<CallFacts>();
        var skipped = new List<string>();
        var done = new List<(CallWindow Window, int Calls)>();
        string? failure = null;
        foreach (var window in sync.Plan(now, command.MaxWindows))
        {
            var page = await binotel.ListCallsAsync(window.From, window.To, cancellationToken);
            if (!page.IsAvailable)
            {
                failure = page.Failure;
                break;
            }

            read.AddRange(page.Calls);
            skipped.AddRange(page.Skipped);
            done.Add((window, page.Calls.Count + page.Skipped.Count));
        }

        var upsert = await CallUpsert.ApplyAsync(read, calls, now, cancellationToken);
        skipped.AddRange(upsert.Skipped);
        foreach (var (window, count) in done) sync.Complete(window, count, now);
        sync.Finish(now, failure);

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.IsRace())
        {
            return Result.Conflict(Concurrent);
        }

        if (failure is not null) return Result.Unavailable(failure);
        return Result.Success(new SyncBinotelCallsResponse(true, done.Count, read.Count, upsert.Added, upsert.Updated,
            skipped, sync.RecentUntil >= now, sync.IsHistoryComplete, sync.HistoryCursor));
    }
}
