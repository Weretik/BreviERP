using Crm.Domain.Quotes.Items;

namespace Crm.Application.Features.Quotes.Shared.Pdf;

/// <summary>
/// A «Вишивка» or «Нанесення» row as the client sees it (QTE-001 R-37): the price of one piece, the quantity and
/// their sum.
/// </summary>
public sealed record QuotePdfDecorationRow(int Quantity, decimal UnitPrice, decimal Total);

/// <summary>The client texts of embroidery and print in a КП (QTE-001 R-37–R-39).</summary>
public static class QuotePdfDecoration
{
    private static readonly System.Globalization.CultureInfo Uk = System.Globalization.CultureInfo.GetCultureInfo("uk-UA");

    /// <summary>
    /// The contrast lines under a product name when embroidery or print is included in its price (R-38): one line per
    /// service with its price for one piece, for example «У ціну виробу включено вишивку: 85 грн/шт.». A zero cost is
    /// already part of a manual price, so its line has no price. Empty when nothing is included.
    /// </summary>
    public static IReadOnlyList<string> IncludedNotes(QuoteIncludedDecoration included)
    {
        var notes = new List<string>(2);
        if (included.Embroidery is { } embroidery) notes.Add(Note("вишивку", embroidery));
        if (included.Print is { } print) notes.Add(Note("шовкографію", print));
        return notes;
    }

    private static string Note(string service, decimal price) => price > 0
        ? $"У ціну виробу включено {service}: {price.ToString(price == decimal.Truncate(price) ? "#,##0" : "#,##0.00", Uk)} грн/шт."
        : $"У ціну виробу включено {service}";

    public static QuotePdfDecorationRow Row(QuoteDecorationRow row) => new(row.Quantity, row.UnitPrice, row.Total);
}
