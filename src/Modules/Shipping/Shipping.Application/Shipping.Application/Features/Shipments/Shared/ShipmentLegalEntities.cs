using BuildingBlocks.Domain.Identifiers.People;
using Shipping.Application.Abstractions.Customers;

namespace Shipping.Application.Features.Shipments.Shared;

/// <summary>The legal entity of the form (CP-004 R-05): it must belong to the client; the saved one keeps its old name and code.</summary>
internal static class ShipmentLegalEntities
{
    /// <param name="saved">The shipment as it is saved; null for a new one.</param>
    public static async Task<DomainResult<ShipmentLegalEntity?>> PickAsync(ICustomerLookup customers, CustomerId customerId,
        Guid? legalEntityId, Shipment? saved, CancellationToken cancellationToken)
    {
        if (CustomerLegalEntityId.FromNullable(legalEntityId) is not { } id)
            return DomainResult<ShipmentLegalEntity?>.Success(null);
        if (saved is not null && saved.LegalEntityId == id)
            return ShipmentLegalEntity.Create(id, saved.LegalEntityName, saved.LegalEntityTaxCode).Map(x => (ShipmentLegalEntity?)x);
        return await customers.FindLegalEntityAsync(customerId, id, cancellationToken) is { } found
            ? ShipmentLegalEntity.Create(id, found.Name, found.TaxCode).Map(x => (ShipmentLegalEntity?)x)
            : ShipmentErrors.LegalEntityNotFound;
    }
}
