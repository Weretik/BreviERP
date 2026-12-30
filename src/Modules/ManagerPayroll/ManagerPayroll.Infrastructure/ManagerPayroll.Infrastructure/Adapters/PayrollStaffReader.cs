using BuildingBlocks.Domain.Identifiers.People;
using Identity.Contracts.Staff;
using ManagerPayroll.Application.Abstractions.Sources;

namespace ManagerPayroll.Infrastructure.Adapters;

/// <summary>Managers from <c>Identity.Contracts</c>.</summary>
internal sealed class PayrollStaffReader(IStaffDirectory staff) : IPayrollStaffReader
{
    public async Task<IReadOnlyList<PayrollManager>> ListAsync(IReadOnlyCollection<UserId> alsoIds,
        CancellationToken cancellationToken)
    {
        var active = await staff.ListActiveAsync([StaffRoles.Manager], cancellationToken);
        var missing = alsoIds.Select(x => x.Value).Except(active.Select(x => x.Id)).ToArray();
        var others = missing.Length == 0 ? [] : await staff.ListByIdsAsync(missing, cancellationToken);
        return active.Concat(others.Where(x => x.IsInAnyRole(StaffRoles.Manager)))
            .Select(x => new PayrollManager(new UserId(x.Id), x.DisplayName))
            .OrderBy(x => x.Name, StringComparer.Ordinal).ToArray();
    }
}
