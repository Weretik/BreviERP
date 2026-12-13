using BuildingBlocks.Domain.Identifiers.Orders;
using BuildingBlocks.Domain.Identifiers.Products;
using Crm.Domain.Embroidery.Saved;
using Crm.Domain.Quotes;
using Crm.Domain.Quotes.Enums;

namespace Crm.Domain.Quotes.Items;

/// <summary>A product line of a КП with its price rows (fabric variants or the PPE row).</summary>
public sealed class QuoteItem
{
    private readonly List<QuoteItemOption> _options = [];
    private readonly List<QuoteItemLine> _lines = [];

    private QuoteItem() { }

    private QuoteItem(
        int position, QuoteItemKind kind, ProductId? productId, QuoteItemTexts texts, IEnumerable<QuoteItemOption> options,
        IEnumerable<QuoteItemLine>? lines = null)
    {
        Position = position;
        Kind = kind;
        ProductId = productId;
        Code = QuoteText.Normalize(texts.Code);
        Name = texts.Name.Trim();
        Subtitle = QuoteText.Normalize(texts.Subtitle);
        Description = QuoteText.Normalize(texts.Description);
        SiteUrl = QuoteText.Normalize(texts.SiteUrl);
        PhotoUrl = QuoteText.Normalize(texts.PhotoUrl);
        Season = QuoteText.Normalize(texts.Season);
        SupplierUrl = QuoteText.Normalize(texts.SupplierUrl);
        SupplierName = QuoteText.Normalize(texts.SupplierName);
        _options.AddRange(options);
        if (lines is not null) _lines.AddRange(lines);
    }

    public static QuoteItem Create(
        int position, QuoteItemKind kind, ProductId? productId, QuoteItemTexts texts, IEnumerable<QuoteItemOption> options,
        IEnumerable<QuoteItemLine>? lines = null) =>
        new(position, kind, productId, texts, options, lines);

    public QuoteItemId Id { get; private set; }
    public QuoteId QuoteId { get; private set; }
    public int Position { get; private set; }
    public QuoteItemKind Kind { get; private set; }

    /// <summary>Catalog product; null for a one-off PPE and a «Виріб з нуля», the source model of a changed one.</summary>
    public ProductId? ProductId { get; private set; }

    public string? Code { get; private set; }
    public string Name { get; private set; } = null!;
    public string? Subtitle { get; private set; }

    /// <summary>«Опис позиції у КП»: copied from the Catalog quote description, editable in this КП only (R-06).</summary>
    public string? Description { get; private set; }

    public string? SiteUrl { get; private set; }
    public string? PhotoUrl { get; private set; }
    public string? Season { get; private set; }
    public string? SupplierUrl { get; private set; }

    /// <summary>«Постачальник» of a one-off PPE: a name picked from the suppliers or typed; manager only.</summary>
    public string? SupplierName { get; private set; }

    /// <summary>The saved «Ціна вишивки» calculation of an <see cref="QuoteItemKind.Embroidery"/> item; null otherwise.</summary>
    public EmbroiderySavedCalculationId? EmbroideryCalculationId { get; private set; }

    public IReadOnlyList<QuoteItemOption> Options => _options;

    /// <summary>The composition of a «Виріб з нуля» or changed model, shared by all its fabrics; empty otherwise.</summary>
    public IReadOnlyList<QuoteItemLine> Lines => _lines;

    /// <summary>A new item with the same texts, composition and saved prices, for a copy of the КП.</summary>
    public QuoteItem Copy() => new QuoteItem(Position, Kind, ProductId,
        new QuoteItemTexts(Code, Name, Subtitle, Description, SiteUrl, PhotoUrl, Season, SupplierUrl, SupplierName),
        _options.OrderBy(x => x.Position).Select(x => x.Copy()),
        _lines.OrderBy(x => x.Position).Select(x => x.Copy())) { EmbroideryCalculationId = EmbroideryCalculationId };

    /// <summary>An embroidery item made from a saved calculation; it has one price row and no Catalog product.</summary>
    public static QuoteItem Embroidery(int position, EmbroiderySavedCalculationId calculationId, QuoteItemTexts texts, QuoteItemOption option)
    {
        if (calculationId.Value <= 0) throw new ArgumentOutOfRangeException(nameof(calculationId));
        return new QuoteItem(position, QuoteItemKind.Embroidery, null, texts, [option])
        {
            EmbroideryCalculationId = calculationId
        };
    }

    /// <summary>R-10: the client must see at least one positive price of the item.</summary>
    public bool ShowsPositivePrice => _options.Any(x => x.ShowsPositivePrice);
}

/// <summary>Display texts of an item.</summary>
public sealed record QuoteItemTexts(
    string? Code,
    string Name,
    string? Subtitle,
    string? Description,
    string? SiteUrl,
    string? PhotoUrl,
    string? Season,
    string? SupplierUrl,
    string? SupplierName = null);
