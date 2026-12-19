namespace Shipping.Application.Features.Addresses.Shared;

/// <summary>A delivery address as «Відправки» shows it; <paramref name="Title"/> is «Київ, відділення №12».</summary>
public sealed record DeliveryAddressDto(
    Guid Id,
    string Kind,
    string City,
    string Point,
    string RecipientName,
    string RecipientPhone,
    string? Label,
    string? Comment,
    bool IsDefault,
    string Title,
    DateTimeOffset CreatedAt)
{
    public static DeliveryAddressDto Of(DeliveryAddress address)
    {
        var content = address.Content;
        return new DeliveryAddressDto(address.Id.Value, AddressKinds.Name(content.Kind), content.City, content.Point,
            content.RecipientName, content.RecipientPhone, content.Label, content.Comment, address.IsDefault,
            content.Title, address.CreatedAt);
    }
}
