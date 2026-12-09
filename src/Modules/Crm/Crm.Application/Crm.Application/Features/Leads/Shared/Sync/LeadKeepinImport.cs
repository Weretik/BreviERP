using BuildingBlocks.Application.KeepinCrm;
using Crm.Domain.Leads.Identifiers;
using Crm.Domain.Leads;
using Crm.Application.Features.Leads.Shared.Access;
using Crm.Application.Abstractions.Leads;
using Crm.Domain.Leads.ValueObjects;

namespace Crm.Application.Features.Leads.Shared.Sync;

/// <summary>
/// KeepinCRM leads → leads (LEAD-001 R-16), the step `keepin-leads` of the daily job and the second half of
/// «Синхронізувати зараз». Reads every lead first, then applies them in one transaction under the leads sync lock: a
/// lead linked by <see cref="Lead.KeepinCrmClientId"/> is refreshed, a lead with the same company name is linked, the rest
/// are created. The owner, stage and calls are never touched, nothing is deleted; a rerun changes nothing. The whole run
/// holds the shared KeepinCRM read lock, so it never reads KeepinCRM together with another import or sync.
/// </summary>
public sealed class LeadKeepinImport(ILeadStore store, IKeepinCrmLeadSource source, IKeepinCrmReadLock readLock,
    TimeProvider clock, ILogger<LeadKeepinImport> logger)
{
    public async Task<Result<LeadKeepinSyncResponse>> RunAsync(CancellationToken cancellationToken)
    {
        await using var held = await readLock.TryAcquireAsync(cancellationToken);
        if (held is null) return Result<LeadKeepinSyncResponse>.Conflict(KeepinCrmReadRun.AlreadyRunning);

        var now = clock.GetUtcNow();
        IReadOnlyList<LeadKeepinCard> cards;
        try
        {
            cards = await source.GetAllAsync(cancellationToken);
        }
        catch (KeepinCrmLeadsUnavailableException error)
        {
            await RecordAsync(state => state.Failed(now, error.Message), cancellationToken);
            logger.LogWarning("KeepinCRM leads import failed: {Error}", error.Message);
            return Result<LeadKeepinSyncResponse>.Unavailable(error.Message);
        }

        int added = 0, linked = 0, updated = 0;
        var skipped = new List<string>();
        await using (var scope = await store.TryBeginSyncAsync(cancellationToken))
        {
            if (scope is null) return Result<LeadKeepinSyncResponse>.Conflict(LeadMessages.SyncRunning);

            var all = await store.Leads.ToListAsync(cancellationToken);
            var byKeepin = all.Where(x => x.KeepinCrmClientId is not null).ToDictionary(x => x.KeepinCrmClientId!.Value);
            var byName = all.ToDictionary(x => x.NameKey, StringComparer.Ordinal);
            var today = LeadClock.KyivDate(now);
            foreach (var card in cards)
            {
                if (byKeepin.TryGetValue(card.ClientId, out var linkedLead))
                {
                    if (linkedLead.ApplyKeepin(card, now)) updated++;
                    continue;
                }

                var key = Lead.KeyOf(card.Name ?? "");
                if (key.Length == 0)
                {
                    skipped.Add($"#{card.ClientId}");
                    continue;
                }

                if (byName.TryGetValue(key, out var same))
                {
                    if (same.KeepinCrmClientId is not null)
                    {
                        skipped.Add($"«{card.Name}»");
                        continue;
                    }

                    same.ApplyKeepin(card, now);
                    byKeepin[card.ClientId] = same;
                    linked++;
                    continue;
                }

                var created = Lead.CreateFromKeepin(card, today, now);
                if (created.IsFailure)
                {
                    skipped.Add($"#{card.ClientId}");
                    continue;
                }

                store.Leads.Add(created.Value);
                byKeepin[card.ClientId] = byName[key] = created.Value;
                added++;
            }

            var warning = skipped.Count == 0
                ? null
                : "Не перенесено лідів KeepinCRM без назви або з назвою, що вже є в іншого ліда KeepinCRM: " +
                  string.Join(", ", skipped) + ".";
            await RecordAsync(state => state.Succeeded(now, cards.Count, added, updated + linked, warning),
                cancellationToken, save: false);
            await store.SaveChangesAsync(cancellationToken);
            await scope.CommitAsync(cancellationToken);
            logger.LogInformation(
                "KeepinCRM leads imported: {Received} received, {Added} added, {Linked} linked, {Updated} updated, {Skipped} skipped",
                cards.Count, added, linked, updated, skipped.Count);
            return Result.Success(new LeadKeepinSyncResponse(cards.Count, added, linked, updated, skipped.Count, warning, null));
        }
    }

    private async Task RecordAsync(Action<LeadSyncState> change, CancellationToken cancellationToken, bool save = true)
    {
        var state = await store.LeadSyncStates.FindAsync([new LeadSyncStateId(LeadSyncState.KeepinCrm)], cancellationToken);
        if (state is null) store.LeadSyncStates.Add(state = LeadSyncState.Create(LeadSyncState.KeepinCrm));
        change(state);
        if (save) await store.SaveChangesAsync(cancellationToken);
    }
}
