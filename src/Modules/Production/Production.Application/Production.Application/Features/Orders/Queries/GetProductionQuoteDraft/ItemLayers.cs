using Production.Application.Abstractions.Sales;
using Production.Application.Features.Orders.Queries.GetProductionQuoteDraft.Results;
using Production.Domain.FabricNorms;

namespace Production.Application.Features.Orders.Queries.GetProductionQuoteDraft;

/// <summary>The extra fabrics (lining, insulation, fleece) of a model's composition for one fabric variant.</summary>
public static class ItemLayers
{
    public static IReadOnlyList<ProductionQuoteDraftLayer> For(IReadOnlyList<ProductionModelComposition> compositions,
        int? productId, string? modelCode, long? articleId)
    {
        var composition = compositions.FirstOrDefault(x => productId is { } id && x.ProductId == id)
                          ?? compositions.FirstOrDefault(x => modelCode is not null
                              && string.Equals(x.ModelCode, modelCode, StringComparison.OrdinalIgnoreCase));
        return (composition?.Lines ?? [])
            .Where(x => x.Unit == "Metre" && x.Quantity > 0 && (x.ArticleId is null || x.ArticleId == articleId))
            .Select(x => (Purpose: ModelLayer.PurposeOf(x.Name), Line: x))
            .Where(x => x.Purpose is not null)
            .Select(x => new ProductionQuoteDraftLayer(x.Purpose!, x.Line.Code, x.Line.Name, x.Line.Quantity))
            .ToList();
    }
}
