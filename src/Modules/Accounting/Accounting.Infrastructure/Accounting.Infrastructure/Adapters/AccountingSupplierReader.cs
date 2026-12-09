using System.Globalization;

using Accounting.Application.Abstractions;

using Counterparties.Contracts.Suppliers;

namespace Accounting.Infrastructure.Adapters;

/// <summary>«Постачальники» (Counterparties) for the operations of «Бухгалтерія».</summary>
internal sealed class AccountingSupplierReader(ISupplierDirectory suppliers) : IAccountingSupplierReader
{
    public async Task<IReadOnlyList<AccountingParty>> ListAsync(CancellationToken cancellationToken) =>
        (await suppliers.ListAsync(cancellationToken))
        .Select(x => new AccountingParty(x.Id.ToString(CultureInfo.InvariantCulture), x.Name, string.Empty, x.IsActive,
            x.KeepinCrmId))
        .ToArray();
}
