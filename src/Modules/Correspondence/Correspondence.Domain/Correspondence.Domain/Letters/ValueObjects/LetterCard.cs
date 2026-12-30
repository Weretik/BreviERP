using BuildingBlocks.Domain.Identifiers.People;

namespace Correspondence.Domain.Letters.ValueObjects;

/// <summary>The card a letter is attached to by hand: a client or a lead, never both (MAIL-001 R-05).</summary>
public readonly record struct LetterCard
{
    private LetterCard(CustomerId? customer, LeadId? lead)
    {
        CustomerId = customer;
        LeadId = lead;
    }

    public CustomerId? CustomerId { get; }
    public LeadId? LeadId { get; }

    public static LetterCard Customer(CustomerId id) => new(id, null);

    public static LetterCard Lead(LeadId id) => new(null, id);
}
