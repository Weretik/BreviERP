using BuildingBlocks.Domain.Identifiers.People;

namespace Shipping.Application.Abstractions.Customers;

/// <summary>Clients of «Контрагенти › Клієнти» by their public id (SHP-001 D1); adapter over Counterparties.Contracts.</summary>
public interface ICustomerLookup
{
    /// <summary>The internal id of any client, active or not, for reading its card; null when there is no such client.</summary>
    Task<CustomerId?> FindIdAsync(Guid publicId, CancellationToken cancellationToken);

    /// <summary>
    /// The card with this public id and every client merged into it, whose shipments the card shows too (CP-004 R-06);
    /// empty when there is no such card.
    /// </summary>
    Task<IReadOnlyList<CustomerId>> FindCardIdsAsync(Guid publicId, CancellationToken cancellationToken);

    /// <summary>The legal entity of this client a shipment chooses (CP-004 R-05); null when the client has no such entity.</summary>
    Task<ShippingLegalEntity?> FindLegalEntityAsync(CustomerId customerId, CustomerLegalEntityId legalEntityId,
        CancellationToken cancellationToken);

    /// <summary>An active, not merged client, for adding an address or a shipment; null otherwise.</summary>
    Task<ShippingCustomer?> FindActiveAsync(Guid publicId, CancellationToken cancellationToken);
}
