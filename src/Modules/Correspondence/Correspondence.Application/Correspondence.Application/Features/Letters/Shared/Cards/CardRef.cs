namespace Correspondence.Application.Features.Letters.Shared.Cards;

/// <summary>A card a letter can be in: a client, or a lead that is not a client yet. Exactly one id is set.</summary>
public readonly record struct CardRef(Guid? CustomerPublicId, LeadId? LeadId)
{
    public static CardRef Customer(Guid publicId) => new(publicId, null);

    public static CardRef Lead(LeadId id) => new(null, id);
}
