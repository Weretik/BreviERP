namespace Correspondence.Application.Features.Letters.Shared.Cards;

/// <summary>Whose the addresses are (MAIL-001 R-04): address → its cards, and the cards' names.</summary>
public sealed class CardIndex(IReadOnlyDictionary<string, IReadOnlyList<CardRef>> cards,
    IReadOnlyDictionary<CardRef, string> names)
{
    public static CardIndex Empty { get; } =
        new(new Dictionary<string, IReadOnlyList<CardRef>>(), new Dictionary<CardRef, string>());

    /// <summary>Addresses that at least one card has.</summary>
    public IEnumerable<string> Known => cards.Keys;

    /// <summary>Addresses that several cards share.</summary>
    public IEnumerable<string> Shared => cards.Where(x => x.Value.Count > 1).Select(x => x.Key);

    public IReadOnlyList<CardRef> Of(string address) => cards.GetValueOrDefault(address) ?? [];

    /// <summary>True when the address belongs to this card and no other.</summary>
    public bool IsOnly(string address, CardRef card) => Of(address) is [var only] && only == card;

    public string Name(CardRef card) => names.GetValueOrDefault(card) ?? string.Empty;
}
