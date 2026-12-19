using Shipping.Application.Features.Addresses.Shared;

namespace Shipping.Api.Endpoints.Addresses.CreateDeliveryAddress;

/// <param name="Kind"><c>branch</c>, <c>postomat</c> or <c>courier</c>.</param>
/// <param name="City">The city or village, up to 100 characters.</param>
/// <param name="Point">The branch or parcel locker number, or the street, house and flat for a courier.</param>
/// <param name="RecipientName">Who receives, up to 150 characters.</param>
/// <param name="RecipientPhone">A Ukrainian phone: «067 123-45-67», «+380671234567».</param>
/// <param name="Label">An optional short name, such as «Склад».</param>
/// <param name="Comment">An optional note.</param>
/// <param name="RequestId">New for every form: a repeat returns the first address.</param>
public sealed record CreateDeliveryAddressRequest(
    string? Kind,
    string? City,
    string? Point,
    string? RecipientName,
    string? RecipientPhone,
    string? Label,
    string? Comment,
    Guid? RequestId)
{
    public AddressInput ToInput() => new(Kind, City, Point, RecipientName, RecipientPhone, Label, Comment);
}
