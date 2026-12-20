using Accounting.Application.Abstractions;
using Accounting.Domain.Receivables;

namespace Accounting.Application.Features.Receivables.Shared;

/// <summary>Reads of the policy and of a client's opening balance without tracking (REC-001 R-07).</summary>
internal static class ReceivablesReads
{
    public static Task<ReceivablesPolicy?> PolicyAsync(IAccountingDbContext db, CancellationToken cancellationToken) =>
        db.ReceivablesPolicies.AsNoTracking().FirstOrDefaultAsync(x => x.Id == ReceivablesPolicyId.Single,
            cancellationToken);

    public static Task<CustomerOpeningBalance?> OpeningAsync(IAccountingDbContext db, Guid customerId,
        CancellationToken cancellationToken) =>
        db.CustomerOpeningBalances.AsNoTracking().FirstOrDefaultAsync(x => x.CustomerPublicId == customerId,
            cancellationToken);
}
