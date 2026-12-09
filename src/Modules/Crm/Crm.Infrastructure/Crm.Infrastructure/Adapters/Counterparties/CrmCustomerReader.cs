using BuildingBlocks.Domain.Identifiers.People;
using Counterparties.Contracts.Customers;
using Crm.Application.Abstractions.Customers;
using Crm.Domain.Quotes.ValueObjects;

namespace Crm.Infrastructure.Adapters.Counterparties;

/// <summary>Clients for КП, tasks and embroidery through Counterparties.Contracts (CP-001).</summary>
internal sealed class CrmCustomerReader(ICustomerDirectory customers) : ICrmCustomerReader
{
    public async Task<CrmCustomer?> FindActiveAsync(Guid publicId, CancellationToken cancellationToken) =>
        await customers.FindActiveAsync(publicId, cancellationToken) is { } customer
            ? new CrmCustomer(Ids(customer), customer.DisplayName)
            : null;

    public async Task<IReadOnlyDictionary<string, QuoteCustomer>> FindActiveByKeepinIdsAsync(
        IReadOnlyCollection<string> keepinIds, CancellationToken cancellationToken) =>
        (await customers.FindActiveByKeepinIdsAsync(keepinIds, cancellationToken))
        .ToDictionary(x => x.Key, x => Ids(x.Value));

    private static QuoteCustomer Ids(CustomerRef customer) => new(new CustomerId(customer.Id), customer.PublicId);
}
