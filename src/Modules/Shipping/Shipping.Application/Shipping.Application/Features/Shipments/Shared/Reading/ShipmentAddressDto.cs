using Shipping.Application.Features.Addresses.Shared;

namespace Shipping.Application.Features.Shipments.Shared.Reading;

/// <summary>The copy of the delivery address a shipment keeps.</summary>
public sealed record ShipmentAddressDto(string Kind, string City, string Point, string RecipientName,
    string RecipientPhone, string Title)
{
    public static ShipmentAddressDto Of(AddressContent content) => new(AddressKinds.Name(content.Kind), content.City,
        content.Point, content.RecipientName, content.RecipientPhone, content.Title);
}
