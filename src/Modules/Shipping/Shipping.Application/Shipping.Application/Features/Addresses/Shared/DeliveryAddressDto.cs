using System.Linq.Expressions;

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
    /// <summary>
    /// The read projection (module rules, CQRS level 1): SQL selects only these columns, never the address book; the
    /// kind name and the title are made from them on the client.
    /// </summary>
    public static readonly Expression<Func<DeliveryAddress, DeliveryAddressDto>> Projection = x => new DeliveryAddressDto(
        x.Id.Value, AddressKinds.Name(x.Content.Kind), x.Content.City, x.Content.Point, x.Content.RecipientName,
        x.Content.RecipientPhone, x.Content.Label, x.Content.Comment, x.IsDefault,
        AddressContent.TitleOf(x.Content.Kind, x.Content.City, x.Content.Point), x.CreatedAt);

    /// <summary>The answer of a command that has just changed the address.</summary>
    public static DeliveryAddressDto Of(DeliveryAddress address)
    {
        var content = address.Content;
        return new DeliveryAddressDto(address.Id.Value, AddressKinds.Name(content.Kind), content.City, content.Point,
            content.RecipientName, content.RecipientPhone, content.Label, content.Comment, address.IsDefault,
            content.Title, address.CreatedAt);
    }
}
