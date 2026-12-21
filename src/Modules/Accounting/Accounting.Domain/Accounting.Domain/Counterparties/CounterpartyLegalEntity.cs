using BuildingBlocks.Domain.Identifiers.People;

namespace Accounting.Domain.Counterparties;

/// <summary>
/// The client's legal entity that paid or was paid (CP-004 R-05): its id in Counterparties and the name and code as they
/// were when it was chosen, so a later change of the card does not rewrite the operation.
/// </summary>
public readonly record struct CounterpartyLegalEntity
{
    public const int NameMaxLength = 500;
    public const int TaxCodeMaxLength = 80;

    private CounterpartyLegalEntity(CustomerLegalEntityId id, string name, string? taxCode)
    {
        Id = id;
        Name = name;
        TaxCode = taxCode;
    }

    public CustomerLegalEntityId Id { get; }
    public string Name { get; }
    public string? TaxCode { get; }

    public static DomainResult<CounterpartyLegalEntity> Create(CustomerLegalEntityId id, string? name, string? taxCode)
    {
        var text = name?.Trim();
        var code = string.IsNullOrWhiteSpace(taxCode) ? null : taxCode.Trim();
        if (id.Value == Guid.Empty || string.IsNullOrEmpty(text) || text.Length > NameMaxLength
            || code?.Length > TaxCodeMaxLength)
            return NotFound();
        return new CounterpartyLegalEntity(id, text, code);
    }

    /// <summary>The snapshot an operation keeps in its columns; null when no entity was chosen.</summary>
    internal static CounterpartyLegalEntity? FromStored(CustomerLegalEntityId? id, string? name, string? taxCode) =>
        id is { } known && name is not null ? new CounterpartyLegalEntity(known, name, taxCode) : null;

    public static Error NotFound() => AccountingErrors.Rule("Accounting.Counterparty.LegalEntity",
        "Юрособу не знайдено в картці цього клієнта. Оберіть іншу.");
}
