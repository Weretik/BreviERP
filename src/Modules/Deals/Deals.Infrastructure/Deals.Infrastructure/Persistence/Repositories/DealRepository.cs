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
        return await db.Deals.Include(x => x.Lines)
            .Where(x => wanted.Contains(x.KeepinCrmAgreementId))
            .AsSplitQuery()
            .ToListAsync(cancellationToken);
    }

    public void Add(Deal deal) => db.Deals.Add(deal);
}
