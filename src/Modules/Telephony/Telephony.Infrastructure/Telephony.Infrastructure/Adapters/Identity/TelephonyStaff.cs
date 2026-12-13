using Identity.Contracts.Staff;
using Telephony.Application.Abstractions.People;

namespace Telephony.Infrastructure.Adapters.Identity;

/// <summary>Staff for internal numbers through Identity.Contracts (TEL-001 R-09): active Admin and Manager users.</summary>
internal sealed class TelephonyStaff(IStaffDirectory staff) : ITelephonyStaff
{
    public async Task<IReadOnlyList<TelephonyStaffMember>> ListAsync(CancellationToken cancellationToken) =>
        (await staff.ListActiveAsync([StaffRoles.Admin, StaffRoles.Manager], cancellationToken))
        .Select(x => new TelephonyStaffMember(x.Id, x.DisplayName)).ToArray();

    public async Task<TelephonyStaffMember?> FindActiveAsync(int userId, CancellationToken cancellationToken) =>
        await staff.FindAsync(userId, cancellationToken) is { IsLockedOut: false } account
            ? new TelephonyStaffMember(account.Id, account.DisplayName)
            : null;
}
