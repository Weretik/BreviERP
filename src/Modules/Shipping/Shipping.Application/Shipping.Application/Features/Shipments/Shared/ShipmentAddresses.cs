using BuildingBlocks.Domain.Identifiers.People;

namespace Shipping.Application.Features.Shipments.Shared;

/// <summary>The content of one of the client's own addresses, which a shipment copies (SHP-001 R-03).</summary>
public static class ShipmentAddresses
{
    public static async Task<DomainResult<AddressContent>> PickAsync(IShippingDbContext db, CustomerId customerId,
        Guid addressId, CancellationToken cancellationToken)
    {
        var id = new DeliveryAddressId(addressId);
        var address = await db.AddressBooks.AsNoTracking().Where(x => x.CustomerId == customerId)
            .SelectMany(x => x.Addresses).Where(x => x.Id == id).SingleOrDefaultAsync(cancellationToken);
        return address is null ? ShipmentErrors.AddressRequired : address.Content;
    }
}
