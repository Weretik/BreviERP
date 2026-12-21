using BuildingBlocks.Domain.Identifiers.People;

namespace Shipping.Domain.Shipments;

/// <summary>
/// The client's legal entity the parcel was sent to (CP-004 R-05): its id in Counterparties and the name and code as they
/// were when it was chosen, so a later change of the card does not rewrite the shipment.
/// </summary>
public readonly record struct ShipmentLegalEntity
{
    public const int NameMaxLength = 500;
    public const int TaxCodeMaxLength = 80;

    private ShipmentLegalEntity(CustomerLegalEntityId id, string name, string? taxCode)
    {
        Id = id;
        Name = name;
        TaxCode = taxCode;
    }

    public CustomerLegalEntityId Id { get; }
    public string Name { get; }
    public string? TaxCode { get; }

    public static DomainResult<ShipmentLegalEntity> Create(CustomerLegalEntityId id, string? name, string? taxCode)
    {
        var text = name?.Trim();
        var code = string.IsNullOrWhiteSpace(taxCode) ? null : taxCode.Trim();
        if (id.Value == Guid.Empty || string.IsNullOrEmpty(text) || text.Length > NameMaxLength
            || code?.Length > TaxCodeMaxLength)
            return ShipmentErrors.LegalEntityNotFound;
        return new ShipmentLegalEntity(id, text, code);
    }
}
