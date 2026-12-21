using BuildingBlocks.Domain.Identifiers.People;
using Counterparties.Contracts.Customers;
using Counterparties.Contracts.Customers.LegalEntities;
using Shipping.Application.Abstractions.Customers;

namespace Shipping.Infrastructure.Adapters.Counterparties;

/// <summary>Clients of «Контрагенти › Клієнти» through Counterparties.Contracts (SHP-001 D1).</summary>
internal sealed class CustomerLookup(ICustomerDirectory customers, ICustomerLegalEntityDirectory legalEntities) : ICustomerLookup
{
    public async Task<CustomerId?> FindIdAsync(Guid publicId, CancellationToken cancellationToken) =>
        await customers.FindInternalIdAsync(publicId, cancellationToken) is { } id ? new CustomerId(id) : null;

    public async Task<IReadOnlyList<CustomerId>> FindCardIdsAsync(Guid publicId, CancellationToken cancellationToken) =>
        await customers.FindLinkKeysAsync(publicId, cancellationToken) is { } keys
            ? keys.InternalIds.Select(x => new CustomerId(x)).ToArray()
            : [];

    public async Task<ShippingLegalEntity?> FindLegalEntityAsync(CustomerId customerId,
        CustomerLegalEntityId legalEntityId, CancellationToken cancellationToken) =>
        await legalEntities.FindAsync(legalEntityId.Value, cancellationToken) is { } found && found.CustomerId == customerId.Value
            ? new ShippingLegalEntity(legalEntityId, found.Name, found.TaxCode)
            : null;

    public async Task<ShippingCustomer?> FindActiveAsync(Guid publicId, CancellationToken cancellationToken) =>
        await customers.FindActiveAsync(publicId, cancellationToken) is { } customer
            ? new ShippingCustomer(new CustomerId(customer.Id), customer.DisplayName)
            : null;
}
