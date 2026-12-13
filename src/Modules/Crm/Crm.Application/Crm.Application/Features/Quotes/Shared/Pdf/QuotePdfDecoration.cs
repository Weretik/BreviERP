using Crm.Domain.Quotes.Items;

namespace Crm.Application.Features.Quotes.Shared.Pdf;

/// <summary>
/// A «Вишивка» or «Нанесення» row as the client sees it (QTE-001 R-36): the price of one piece, the quantity and
/// their sum.
/// </summary>
public sealed record QuotePdfDecorationRow(int Quantity, decimal UnitPrice, decimal Total);

/// <summary>The client texts of embroidery and print in a КП (QTE-001 R-36–R-38).</summary>
public static class QuotePdfDecoration
{
    /// <summary>
    /// The bold line under a product name when embroidery or print is included in its price (R-37); null when none.
    /// </summary>
    public static string? IncludedNote(QuoteIncludedDecoration included) =>
        (included.Embroidery, included.Print) switch
        {
            (not null, not null) => "У ціну виробу включені вишивка та шовкографія",
            (not null, null) => "У ціну виробу включена вишивка",
            (null, not null) => "У ціну виробу включена шовкографія",
            _ => null
        };

    public static QuotePdfDecorationRow Row(QuoteDecorationRow row) => new(row.Quantity, row.UnitPrice, row.Total);
}
