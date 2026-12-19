using BuildingBlocks.Domain.Results;
using Crm.Domain.Quotes.Errors;

namespace Crm.Domain.Quotes.Items;

/// <summary>
/// Embroidery and print included in the price of a product (QTE-001 R-38): the cost of each for one piece is added
/// to every price of the item, and the client sees a contrast line with the service and its piece price under the product name instead of a separate row.
/// A zero cost keeps the line without changing the prices (the cost is already in a manual price).
/// </summary>
public readonly record struct QuoteIncludedDecoration
{
    private QuoteIncludedDecoration(decimal? embroidery, decimal? print)
    {
        Embroidery = embroidery;
        Print = print;
    }

    public static readonly QuoteIncludedDecoration None = default;

    /// <summary>The embroidery cost of one piece; null when the item has no embroidery.</summary>
    public decimal? Embroidery { get; }

    /// <summary>The print («шовкографія») cost of one piece; null when the item has no print.</summary>
    public decimal? Print { get; }

    public bool IsEmpty => Embroidery is null && Print is null;

    /// <summary>What is added to each price of the item.</summary>
    public decimal PerUnit => (Embroidery ?? 0) + (Print ?? 0);

    public static DomainResult<QuoteIncludedDecoration> Create(decimal? embroidery, decimal? print)
    {
        if (!Valid(embroidery) || !Valid(print)) return QuoteErrors.IncludedDecorationPrice();
        return new QuoteIncludedDecoration(embroidery, print);
    }

    private static bool Valid(decimal? price) =>
        price is null || (price >= 0 && price <= QuoteLimits.MaxPrice && decimal.Round(price.Value, 2) == price);
}
