using Crm.Domain.Quotes.Enums;
using Crm.Domain.Quotes.Items;

namespace Crm.Application.Features.Quotes.Shared.Building;

/// <summary>
/// Embroidery and print in a КП typed by the manager (QTE-001 R-36–R-38): a «Вишивка» or «Нанесення» row of its own
/// (R-36), or the cost of one piece included in the price of a product (R-37).
/// </summary>
public static class QuoteDecorationItems
{
    public const string EmbroideryName = "Вишивка";
    public const string PrintName = "Нанесення";

    public static string Name(QuoteDecorationKind kind) => kind == QuoteDecorationKind.Print ? PrintName : EmbroideryName;

    /// <summary>A «Вишивка» or «Нанесення» row; the validator has already checked the input's shape.</summary>
    public static Result<QuoteItem> Build(int position, QuoteItemInput input)
    {
        var decoration = input.Decoration!;
        var row = QuoteDecorationRow.Create(Enum.Parse<QuoteDecorationKind>(decoration.Kind), decoration.Quantity,
            decoration.UnitPrice);
        if (row.IsFailure) return row.Error!.ToResult<QuoteItem>();
        return Result.Success(QuoteItem.DecorationItem(position, row.Value, Name(row.Value.Kind), input.Description));
    }

    /// <summary>The item with the embroidery and print the editor includes in its price; none when the input has none.</summary>
    public static Result<QuoteItem> Include(QuoteItem item, QuoteIncludedDecorationInput? input)
    {
        var included = QuoteIncludedDecoration.Create(input?.Embroidery, input?.Print);
        if (included.IsFailure) return included.Error!.ToResult<QuoteItem>();
        var applied = item.Include(included.Value);
        return applied.IsFailure ? applied.Error!.ToResult<QuoteItem>() : Result.Success(item);
    }
}
