using Counterparties.Contracts.Customers;
using Crm.Contracts.Quotes;
using Production.Application.Abstractions.Sales;

namespace Production.Infrastructure.Adapters.Crm;

/// <summary>A Crm client's ids, names and КП numbers for the client card tab «Завдання в цех».</summary>
internal sealed class ProductionCustomerReader(ICustomerDirectory customers, IQuoteReader quotes)
    : IProductionCustomerReader
{
    public Task<long?> FindInternalIdAsync(Guid publicId, CancellationToken cancellationToken) =>
        customers.FindInternalIdAsync(publicId, cancellationToken);

    public async Task<ProductionCustomer?> FindActiveAsync(Guid publicId, CancellationToken cancellationToken) =>
        await customers.FindActiveAsync(publicId, cancellationToken) is { } found
            ? new ProductionCustomer(found.Id, found.PublicId, found.DisplayName)
            : null;

    public async Task<ProductionCustomerLink?> FindLinkAsync(Guid publicId, CancellationToken cancellationToken)
    {
        if (await customers.FindLinkKeysAsync(publicId, cancellationToken) is not { } keys) return null;
        var numbers = await quotes.NumbersForCustomersAsync(keys.PublicIds, cancellationToken);
        return new ProductionCustomerLink(keys.InternalIds, keys.Names, numbers);
    }
}
