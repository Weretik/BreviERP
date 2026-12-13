using BuildingBlocks.Domain.Identifiers.Products;
using Crm.Domain.Quotes;
using Crm.Application.Features.Quotes.Shared;
using Crm.Domain.Quotes.Items;
using Crm.Domain.Quotes.ValueObjects;

namespace Crm.Application.Features.Quotes.Shared.Mapping;

internal static class QuoteResponseMapper
{
    public static QuoteResponse ToResponse(this Quote quote) => new(
        quote.Id.Value, quote.Number, quote.Kind.ToString(), quote.Status.ToString(), quote.InternalName, quote.CustomerPublicId,
        quote.RecipientName, quote.CompanyName, quote.ClientComment, quote.ManagerNote,
        new QuotePersonResponse(quote.AuthorUserId.Value, quote.AuthorName),
        new QuotePersonResponse(quote.ResponsibleUserId.Value, quote.ResponsibleName),
        quote.CreatedAt, quote.UpdatedAt, quote.LastSentAt, quote.Version,
        quote.Items.OrderBy(x => x.Position).Select(ToResponse).ToArray(),
        quote.IntroLayout is { } layout
            ? new QuoteIntroductionResponse(layout.ToString(), quote.RecipientEmail, quote.LetterName,
                quote.LetterSubject, quote.LetterBody)
            : null);

    private static QuoteItemResponse ToResponse(QuoteItem item) => new(
        item.Id.Value, item.Kind.ToString(), item.ProductId?.Value, item.Code, item.Name, item.Subtitle, item.Description,
        item.SiteUrl, item.PhotoUrl, item.Season, item.SupplierUrl,
        item.Options.OrderBy(x => x.Position).Select(ToResponse).ToArray(),
        item.Lines.OrderBy(x => x.Position).Select(x => new QuoteItemLineResponse(x.Id, x.Kind.ToString(),
            x.ReferenceId, x.Name, x.Unit, x.Quantity, x.ManualMinutes, x.CostCode)).ToArray(),
        item.EmbroideryCalculationId?.Value,
        item.SupplierName,
        item.Decoration is { } row
            ? new QuoteDecorationResponse(row.Kind.ToString(), row.Quantity, row.UnitPrice, row.Total)
            : null,
        item.Included is { IsEmpty: false } included
            ? new QuoteIncludedDecorationResponse(included.Embroidery, included.Print, included.PerUnit)
            : null);

    private static QuoteOptionResponse ToResponse(QuoteItemOption option) => new(
        option.Id.Value, option.ArticleId?.Value, option.FabricId?.Value, option.Title, option.Details, option.IsRecommended,
        ToResponse(option.Retail), ToResponse(option.Wholesale), ToResponse(option.Large),
        option.ManualReason, option.ManualByName, option.ManualAt, option.PricesTakenAt, option.FabricMeters,
        option.Fabrics.OrderBy(x => x.Position).Select(x => new QuoteOptionFabricResponse(x.FabricId.Value, x.Name, x.Meters))
            .ToArray(),
        option.FullCost);

    private static QuotePriceResponse ToResponse(QuotePrice price) =>
        new(price.Amount, price.Source, price.IsManual, price.Shown);

    public static QuoteTierPricesResponse Sources(this QuoteItemOption option) =>
        new(option.Retail.Source, option.Wholesale.Source, option.Large.Source);
}
