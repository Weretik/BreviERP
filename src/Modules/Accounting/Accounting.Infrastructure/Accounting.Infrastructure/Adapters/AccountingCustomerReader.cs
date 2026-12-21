using Accounting.Application.Abstractions;
using Counterparties.Contracts.Customers;
using Counterparties.Contracts.Customers.LegalEntities;

namespace Accounting.Infrastructure.Adapters;

/// <summary>«Клієнти» (Counterparties) for the operations of «Бухгалтерія»; every client, since the module is the director's.</summary>
internal sealed class AccountingCustomerReader(ICustomerDirectory customers, ICustomerLegalEntityDirectory legalEntities)
    : IAccountingCustomerReader
{
    public async Task<AccountingPartyPage> SearchAsync(string? search, bool activeOnly, int page, int pageSize,
        CancellationToken cancellationToken)
    {
        var result = await customers.SearchAsync(search, null, activeOnly, page, pageSize, cancellationToken);
        return new AccountingPartyPage(result.Items.Select(Party).ToArray(), result.Total);
    }

    public async Task<IReadOnlyList<AccountingParty>> FindAsync(IReadOnlyCollection<Guid> ids,
        CancellationToken cancellationToken)
    {
        if (ids.Count == 0) return [];
        var result = await customers.SearchAsync(null, ids, false, 1, Math.Max(ids.Count, 1), cancellationToken);
        return result.Items.Select(Party).ToArray();
    }

    public async Task<IReadOnlyList<Guid>> FindCardIdsAsync(Guid id, CancellationToken cancellationToken) =>
        await customers.FindLinkKeysAsync(id, cancellationToken) is { } keys ? keys.PublicIds : [id];

    public async Task<IReadOnlyList<AccountingParty>> FindByKeepinIdsAsync(IReadOnlyCollection<string> keepinIds,
        CancellationToken cancellationToken) =>
        (await customers.FindByKeepinIdsAsync(keepinIds, cancellationToken))
        .Select(x => new AccountingParty(x.PublicId.ToString("D"), x.DisplayName, x.TaxIdentity ?? string.Empty,
            x.Active, x.KeepinId)).ToArray();

    public async Task<IReadOnlyList<AccountingParty>> FindByTaxIdsAsync(IReadOnlyCollection<string> taxIds,
        CancellationToken cancellationToken) =>
        (await legalEntities.FindByTaxCodesAsync(taxIds, cancellationToken))
        .Select(x => new AccountingParty(x.CustomerPublicId.ToString("D"), x.CustomerName, x.TaxCode, x.Active,
            LegalEntity: new AccountingLegalEntity(x.LegalEntityId, x.LegalEntityName, x.TaxCode))).ToArray();

    public async Task<AccountingLegalEntity?> FindLegalEntityAsync(Guid customerId, Guid legalEntityId,
        CancellationToken cancellationToken) =>
        await legalEntities.FindAsync(legalEntityId, cancellationToken) is { } found && found.CustomerPublicId == customerId
            ? new AccountingLegalEntity(found.Id, found.Name, found.TaxCode)
            : null;

    private static AccountingParty Party(CustomerInfo x) =>
        new(x.PublicId.ToString("D"), x.DisplayName, x.TaxIdentity ?? string.Empty, x.Active);
}
