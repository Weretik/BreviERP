using Deals.Application.Abstractions.Identity;
using Identity.Contracts.Staff;

namespace Deals.Infrastructure.Adapters.Identity;

/// <summary>Responsibles of deals (DEAL-003 D3): active Brevi staff with the role Manager or Admin, through Identity.</summary>
internal sealed class DealStaffLookup(IStaffDirectory staff) : IDealStaffLookup
{
    private static readonly string[] Roles = [StaffRoles.Manager, StaffRoles.Admin];

    public async Task<IReadOnlyList<DealStaffMember>> ListAsync(CancellationToken cancellationToken) =>
        (await staff.ListActiveAsync(Roles, cancellationToken)).Select(Member).ToArray();

    public async Task<DealStaffMember?> FindActiveAsync(int userId, CancellationToken cancellationToken) =>
        await staff.FindAsync(userId, cancellationToken) is { IsLockedOut: false } account && account.IsInAnyRole(Roles)
            ? Member(account)
            : null;

    private static DealStaffMember Member(StaffAccount account) => new(account.Id, account.DisplayName, account.IsInAnyRole(StaffRoles.Manager));
}
