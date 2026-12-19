using BuildingBlocks.Domain.Identifiers.People;
using Counterparties.Contracts.Customers;
using Shipping.Application.Abstractions.Customers;

namespace Shipping.Infrastructure.Adapters.Counterparties;

/// <summary>Clients of «Контрагенти › Клієнти» through Counterparties.Contracts (SHP-001 D1).</summary>
internal sealed class CustomerLookup(ICustomerDirectory customers) : ICustomerLookup
{
    public async Task<CustomerId?> FindIdAsync(Guid publicId, CancellationToken cancellationToken) =>
        await customers.FindInternalIdAsync(publicId, cancellationToken) is { } id ? new CustomerId(id) : null;

    public async Task<ShippingCustomer?> FindActiveAsync(Guid publicId, CancellationToken cancellationToken) =>
        await customers.FindActiveAsync(publicId, cancellationToken) is { } customer
            ? new ShippingCustomer(new CustomerId(customer.Id), customer.DisplayName)
            : null;
}
