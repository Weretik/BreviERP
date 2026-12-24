using BuildingBlocks.Application.Idempotency;
using BuildingBlocks.Application.KeepinCrm;
using Deals.Application.Features.Deals.Shared;
using Deals.Application.Abstractions.Identity;
using Deals.Application.Abstractions.KeepinCrm;
using Deals.Application.Features.Deals.Commands.ImportDealsFromKeepinCrm.Source;

namespace Deals.Application.Features.Deals.Commands.ImportDealsFromKeepinCrm;

/// <summary>
/// Upserts deals from KeepinCRM by agreement id (DEAL-001 R-01–R-06): one KeepinCRM run at a time under the shared advisory lock, every
/// page read before anything is written, existing deals and clients loaded in one batch each, one SaveChanges. A
/// repeat adds nothing and leaves unchanged deals untouched; a deal changed in Brevi is left as it is (DEAL-002 D4), a
/// deleted one stays deleted (DEAL-003 R-07); responsibles are matched to employees by name (D3) and a stage not yet in
/// «Етапи угод» is added to its end (D2); an unreadable KeepinCRM changes nothing.
/// </summary>
public sealed class ImportDealsFromKeepinCrmHandler(
    IKeepinCrmReadLock importLock,
    IKeepinCrmAgreementSource source,
    IKeepinCrmCustomerLookup customers,
    IDealStaffLookup staff,
    IDealRepository deals,
    IDealsDbContext db,
    TimeProvider time)
    : ICommandHandler<ImportDealsFromKeepinCrmCommand, Result<ImportDealsFromKeepinCrmResponse>>
{
    public const string AlreadyRunning = KeepinCrmReadRun.AlreadyRunning;
    public const string Concurrent = "Угоди змінилися під час імпорту. Запустіть імпорт ще раз.";

    public async ValueTask<Result<ImportDealsFromKeepinCrmResponse>> Handle(ImportDealsFromKeepinCrmCommand command,
        CancellationToken cancellationToken)
    {
        await using var held = await importLock.TryAcquireAsync(cancellationToken);
        if (held is null) return Result.Conflict(AlreadyRunning);

        var read = await source.GetAllAsync(cancellationToken);
        if (!read.IsAvailable) return Result.Unavailable(read.Failure!);

        var agreements = read.Agreements.GroupBy(x => x.Id).Select(x => x.Last()).ToList();
        var clientIds = agreements.Select(x => x.ClientId).OfType<string>().Distinct(StringComparer.Ordinal).ToList();
        var matches = clientIds.Count == 0
            ? new Dictionary<string, KeepinCrmCustomerMatch>()
            : await customers.FindAsync(clientIds, cancellationToken);
        var existing = (await deals.ListByKeepinCrmAgreementIdsAsync(
                agreements.Select(x => new KeepinCrmAgreementId(x.Id)).ToList(), cancellationToken))
            .ToDictionary(x => x.KeepinCrmAgreementId!.Value.Value);

        var people = new DealResponsibleNameMatcher(await staff.ListAsync(cancellationToken));
        var now = time.GetUtcNow();
        int added = 0, updated = 0, unchanged = 0, customerNotFound = 0, changedInBrevi = 0, deletedInBrevi = 0;
        var skipped = new List<string>();
        foreach (var agreement in agreements)
        {
            var match = agreement.ClientId is { } clientId ? matches.GetValueOrDefault(clientId) : null;
            if (agreement.ClientId is not null && match is null) customerNotFound++;
            var deal = existing.GetValueOrDefault(agreement.Id);
            var mapped = KeepinCrmDealMapper.Map(agreement, match, people, deal?.OpenedAt ?? now);
            if (mapped.IsFailure)
            {
                skipped.Add($"#{agreement.Id}: {mapped.Error!.Message}");
                continue;
            }

            var (details, lines) = mapped.Value;
            if (deal is null)
            {
                var created = Deal.ImportFromKeepinCrm(new KeepinCrmAgreementId(agreement.Id), agreement.UpdatedAt,
                    details, lines, now);
                if (created.IsFailure)
                {
                    skipped.Add($"#{agreement.Id}: {created.Error!.Message}");
                    continue;
                }

                deals.Add(created.Value);
                added++;
                continue;
            }

            var refreshed = deal.RefreshFromKeepinCrm(agreement.UpdatedAt, details, lines, now);
            if (refreshed.IsFailure) skipped.Add($"#{agreement.Id}: {refreshed.Error!.Message}");
            else if (refreshed.Value == KeepinCrmDealRefresh.Updated) updated++;
            else if (refreshed.Value == KeepinCrmDealRefresh.ChangedInBrevi) changedInBrevi++;
            else if (refreshed.Value == KeepinCrmDealRefresh.DeletedInBrevi) deletedInBrevi++;
            else unchanged++;
        }

        await AddNewStagesAsync(agreements, now, cancellationToken);
        try
        {
            // Nothing tracked changed → EF sends nothing; a linked responsible on a deal changed in Brevi is saved too.
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.IsRace())
        {
            return Result.Conflict(Concurrent);
        }

        return Result.Success(new ImportDealsFromKeepinCrmResponse(agreements.Count, added, updated, unchanged,
            customerNotFound, changedInBrevi, deletedInBrevi, skipped));
    }

    /// <summary>Stages KeepinCRM uses that «Етапи угод» lacks go to its end, in the order first seen (DEAL-003 D2).</summary>
    private async Task AddNewStagesAsync(IEnumerable<KeepinCrmAgreement> agreements, DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        var known = await db.DealStages.AsNoTracking().Select(x => new { x.Name, x.Position })
            .ToListAsync(cancellationToken);
        var names = new HashSet<string>(known.Select(x => x.Name), StringComparer.OrdinalIgnoreCase);
        var position = known.Count == 0 ? 0 : known.Max(x => x.Position);
        foreach (var agreement in agreements)
        {
            var stage = Deal.Clean(agreement.StageName);
            if (stage?.Length > DealStage.NameMaxLength) stage = stage[..DealStage.NameMaxLength];
            if (stage is null || !names.Add(stage)) continue;
            if (names.Count > DealStage.MaxStages) break;
            db.DealStages.Add(DealStage.Create(stage, ++position, now));
        }
    }
}
