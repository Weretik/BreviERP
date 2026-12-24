using BuildingBlocks.Domain.Identifiers.People;
using Deals.Application.Abstractions.Identity;

namespace Deals.Application.Features.Deals.Shared;

/// <summary>
/// «Відповідальний» of the list (DEAL-003 D3): the employee's deals, and the KeepinCRM deals that still carry only a
/// name which stands for that employee by the rule of <see cref="DealResponsibleNameMatcher"/>.
/// </summary>
internal static class DealResponsibleFilter
{
    public static async Task<IQueryable<Deal>> OfAsync(IQueryable<Deal> rows, IDealsDbContext db,
        IDealStaffLookup staff, int userId, CancellationToken cancellationToken)
    {
        var responsible = new UserId(userId);
        var saved = await db.Deals.AsNoTracking()
            .Where(x => x.ResponsibleUserId == null && x.ResponsibleName != null)
            .Select(x => x.ResponsibleName!).Distinct()
            .ToListAsync(cancellationToken);
        if (saved.Count == 0) return rows.Where(x => x.ResponsibleUserId == responsible);

        var people = new DealResponsibleNameMatcher(await staff.ListAsync(cancellationToken));
        var names = saved.Where(x => people.Find(x) == responsible).ToList();
        return rows.Where(x => x.ResponsibleUserId == responsible
            || (x.ResponsibleUserId == null && names.Contains(x.ResponsibleName!)));
    }
}
