using Counterparties.Application.Abstractions.Customers.Staff;
using Identity.Contracts.Staff;

namespace Counterparties.Infrastructure.Adapters.Identity;

/// <summary>«Відповідальний менеджер» of clients (CP-002 R-10): active Brevi staff with the role Manager or Admin.</summary>
internal sealed class CustomerStaffLookup(IStaffDirectory staff) : ICustomerStaffLookup
{
    private static readonly string[] Roles = [StaffRoles.Manager, StaffRoles.Admin];

    public async Task<IReadOnlyList<CustomerStaffMember>> ListAsync(CancellationToken cancellationToken) =>
        (await staff.ListActiveAsync(Roles, cancellationToken)).Select(Member).ToArray();

    public async Task<CustomerStaffMember?> FindActiveAsync(int userId, CancellationToken cancellationToken) =>
        await staff.FindAsync(userId, cancellationToken) is { IsLockedOut: false } account && account.IsInAnyRole(Roles)
            ? Member(account)
            : null;

    private static CustomerStaffMember Member(StaffAccount account) => new(account.Id, account.DisplayName);
}
