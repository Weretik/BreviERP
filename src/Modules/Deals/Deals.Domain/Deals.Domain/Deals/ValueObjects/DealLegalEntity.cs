using BuildingBlocks.Domain.Identifiers.People;

namespace Deals.Domain.Deals.ValueObjects;

/// <summary>
/// The client's legal entity that is the party of the deal (CP-004 R-05): its id in Counterparties and the name and code
/// as they were when it was chosen, so a later change of the card does not rewrite the deal.
/// </summary>
public readonly record struct DealLegalEntity
{
    public const int NameMaxLength = 500;
    public const int TaxCodeMaxLength = 80;

    private DealLegalEntity(CustomerLegalEntityId id, string name, string? taxCode)
    {
        Id = id;
        Name = name;
        TaxCode = taxCode;
    }

    public CustomerLegalEntityId Id { get; }
    public string Name { get; }
    public string? TaxCode { get; }

    public static DomainResult<DealLegalEntity> Create(CustomerLegalEntityId id, string? name, string? taxCode)
    {
        var text = Deal.Clean(name);
        var code = Deal.Clean(taxCode);
        if (id.Value == Guid.Empty || text is null || text.Length > NameMaxLength || code?.Length > TaxCodeMaxLength)
            return DealErrors.LegalEntityNotFound;
        return new DealLegalEntity(id, text, code);
    }
}
