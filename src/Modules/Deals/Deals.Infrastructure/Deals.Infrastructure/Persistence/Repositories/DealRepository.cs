using BuildingBlocks.Domain.Identifiers.Orders;
using Deals.Application.Abstractions;
using Deals.Domain.Deals;
using Deals.Domain.Deals.KeepinCrm;
using Microsoft.EntityFrameworkCore;

namespace Deals.Infrastructure.Persistence.Repositories;

/// <summary>Deals for commands, tracked with their lines; the handler saves.</summary>
internal sealed class DealRepository(DealsDbContext db) : IDealRepository
{
    public async Task<IReadOnlyList<Deal>> ListByKeepinCrmAgreementIdsAsync(
        IReadOnlyCollection<KeepinCrmAgreementId> ids, CancellationToken cancellationToken)
    {
        if (ids.Count == 0) return [];
        var wanted = ids.Select(x => (KeepinCrmAgreementId?)x).Distinct().ToList();
        // DEAL-003 R-07: deleted deals are read too, so the import keeps them deleted instead of adding them again.
        return await db.Deals.IgnoreQueryFilters().Include(x => x.Lines)
            .Where(x => wanted.Contains(x.KeepinCrmAgreementId))
            .AsSplitQuery()
            .ToListAsync(cancellationToken);
    }

    public Task<Deal?> GetAsync(DealId id, CancellationToken cancellationToken) =>
        db.Deals.Include(x => x.Lines).AsSplitQuery().SingleOrDefaultAsync(x => x.Id == id, cancellationToken);

    public void Add(Deal deal) => db.Deals.Add(deal);

    public void Forget(Deal deal)
    {
        foreach (var line in deal.Lines) db.Entry(line).State = EntityState.Detached;
        db.Entry(deal).State = EntityState.Detached;
    }
}
