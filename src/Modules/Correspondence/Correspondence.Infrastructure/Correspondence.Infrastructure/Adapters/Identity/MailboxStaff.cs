using Correspondence.Application.Abstractions;
using Identity.Contracts.Staff;

namespace Correspondence.Infrastructure.Adapters.Identity;

/// <summary>Names of mailbox owners through Identity.Contracts (MAIL-001 R-10).</summary>
internal sealed class MailboxStaff(IStaffDirectory staff) : IMailboxStaff
{
    public async Task<string?> FindNameAsync(int userId, CancellationToken cancellationToken) =>
        await staff.FindAsync(userId, cancellationToken) is { IsLockedOut: false } account ? account.DisplayName : null;
}
