namespace Telephony.Application.Features.Calls.Shared;

/// <summary>
/// Adds calls whose Binotel id is new and refreshes known ones (TEL-001 R-02): existing calls are loaded in one query, a
/// repeat writes nothing. The caller saves once.
/// </summary>
public static class CallUpsert
{
    public static async Task<CallUpsertResult> ApplyAsync(IReadOnlyCollection<CallFacts> facts, ICallRepository calls,
        DateTimeOffset now, CancellationToken cancellationToken)
    {
        var latest = facts.GroupBy(x => x.BinotelCallId).Select(x => x.Last()).ToList();
        var ids = latest.Where(x => x.BinotelCallId > 0).Select(x => new BinotelCallId(x.BinotelCallId)).ToList();
        var existing = ids.Count == 0
            ? new Dictionary<long, Call>()
            : (await calls.ListByBinotelIdsAsync(ids, cancellationToken)).ToDictionary(x => x.BinotelCallId.Value);

        int added = 0, updated = 0, unchanged = 0;
        var skipped = new List<string>();
        foreach (var item in latest)
        {
            if (existing.GetValueOrDefault(item.BinotelCallId) is { } call)
            {
                var refreshed = call.Refresh(item, now);
                if (refreshed.IsFailure) skipped.Add($"#{item.BinotelCallId}: {refreshed.Error!.Message}");
                else if (refreshed.Value) updated++;
                else unchanged++;
                continue;
            }

            var recorded = Call.Record(item, now);
            if (recorded.IsFailure)
            {
                skipped.Add($"#{item.BinotelCallId}: {recorded.Error!.Message}");
                continue;
            }

            calls.Add(recorded.Value);
            added++;
        }

        return new CallUpsertResult(added, updated, unchanged, skipped);
    }
}
