using BuildingBlocks.Domain.Results;
using Crm.Domain.Quotes.Enums;
using Crm.Domain.Quotes.Errors;

namespace Crm.Domain.Quotes.Items;

/// <summary>
/// A «Вишивка» or «Нанесення» row of a КП (QTE-001 R-37): the price of one piece typed by the manager and the
/// quantity; the client sees both and their sum.
/// </summary>
public readonly record struct QuoteDecorationRow
{
    private QuoteDecorationRow(QuoteDecorationKind kind, int quantity, decimal unitPrice)
    {
        Kind = kind;
        Quantity = quantity;
        UnitPrice = unitPrice;
    }

    public QuoteDecorationKind Kind { get; }
    public int Quantity { get; }
    public decimal UnitPrice { get; }

    /// <summary>What the client pays for the row: the price of one piece times the quantity.</summary>
    public decimal Total => UnitPrice * Quantity;

    public static DomainResult<QuoteDecorationRow> Create(QuoteDecorationKind kind, int quantity, decimal unitPrice)
    {
        if (!Enum.IsDefined(kind)) return QuoteErrors.DecorationKindUnknown();
        if (quantity is < 1 or > QuoteLimits.MaxDecorationQuantity) return QuoteErrors.DecorationQuantity();
        if (unitPrice <= 0 || unitPrice > QuoteLimits.MaxPrice || decimal.Round(unitPrice, 2) != unitPrice)
            return QuoteErrors.DecorationPrice();
        return new QuoteDecorationRow(kind, quantity, unitPrice);
    }
}
