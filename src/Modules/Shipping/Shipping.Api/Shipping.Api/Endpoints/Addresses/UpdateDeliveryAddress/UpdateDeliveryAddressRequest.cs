using Shipping.Application.Features.Addresses.Shared;

namespace Shipping.Api.Endpoints.Addresses.UpdateDeliveryAddress;

/// <summary>The fields of «Адреса доставки», as in creating it.</summary>
public sealed record UpdateDeliveryAddressRequest(
    string? Kind,
    string? City,
    string? Point,
    string? RecipientName,
    string? RecipientPhone,
    string? Label,
    string? Comment)
{
    public AddressInput ToInput() => new(Kind, City, Point, RecipientName, RecipientPhone, Label, Comment);
}
