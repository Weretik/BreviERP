namespace Shipping.Application.Features.Addresses.Shared;

/// <summary>
/// The fields of «Адреса доставки» (SHP-001 R-01). <paramref name="Kind"/> is <c>branch</c>, <c>postomat</c> or
/// <c>courier</c>.
/// </summary>
public sealed record AddressInput(
    string? Kind,
    string? City,
    string? Point,
    string? RecipientName,
    string? RecipientPhone,
    string? Label,
    string? Comment)
{
    /// <summary>The checked content, or the first broken rule.</summary>
    public DomainResult<AddressContent> ToContent() =>
        AddressContent.Create(AddressKinds.Parse(Kind), City, Point, RecipientName, RecipientPhone, Label, Comment);
}
