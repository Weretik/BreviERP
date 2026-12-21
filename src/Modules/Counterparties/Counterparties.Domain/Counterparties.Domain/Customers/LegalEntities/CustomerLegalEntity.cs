using BuildingBlocks.Domain.Identifiers.People;

namespace Counterparties.Domain.Customers.LegalEntities;

/// <summary>
/// A legal entity the client works through (CP-004 R-01). A part of the <see cref="Customer"/> root: only the root adds,
/// changes, moves or removes it. Documents keep their own copy of its name and code.
/// </summary>
public sealed class CustomerLegalEntity : BaseEntity<CustomerLegalEntityId>
{
    public CustomerId CustomerId { get; private set; }
    public string Name { get; private set; } = null!;
    /// <summary>ЄДРПОУ, ІПН or VAT number.</summary>
    public string? TaxCode { get; private set; }
    public string? Iban { get; private set; }
    public string? Address { get; private set; }
    /// <summary>The entity the card's own «Юридична назва» and «ЄДРПОУ / ІПН» repeat.</summary>
    public bool IsPrimary { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    private CustomerLegalEntity() { }

    internal static CustomerLegalEntity Create(LegalEntityDetails details, bool primary, DateTimeOffset now)
    {
        var entity = new CustomerLegalEntity { Id = CustomerLegalEntityId.New(now), CreatedAt = now, IsPrimary = primary };
        entity.Set(details);
        return entity;
    }

    public LegalEntityDetails Details => LegalEntityDetails.FromCard(Name, TaxCode, Iban, Address);

    internal void Set(LegalEntityDetails details)
    {
        Name = details.Name;
        TaxCode = details.TaxCode;
        Iban = details.Iban;
        Address = details.Address;
    }

    internal void SetPrimary(bool primary) => IsPrimary = primary;

    internal void MoveTo(CustomerId customerId) => CustomerId = customerId;

    /// <summary>The same firm: the same code, or the same name when one of them has no code.</summary>
    internal bool IsSameAs(LegalEntityDetails other) =>
        TaxCode is not null && other.TaxCode is not null
            ? TaxCode == other.TaxCode
            : CustomerText.Normalize(Name) == CustomerText.Normalize(other.Name);
}
