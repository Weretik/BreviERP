using Production.Application.Abstractions;
using Production.Application.Abstractions.Materials;
using Production.Application.Abstractions.Sales;
using Production.Application.Features.Orders.Shared.Rules;
using Production.Domain.FabricNorms;
using Production.Domain.FabricPlans;
using Production.Domain.Orders;
using Production.Domain.Orders.Rules;

namespace Production.Application.Features.Orders.Shared.Items;

/// <summary>
/// Builds the «Опис» of the items of an order from the Catalog model («Комплектація», season), the workshop norm and
/// the fabric of «Тканини». Catalog and Reference are read through their ports, once per order.
/// </summary>
public sealed class ItemDescriptions(IProductionDbContext db, IProductionModelReader models,
    IProductionFabricReader fabrics)
{
    public const string Top = "Верх";

    public async Task<IReadOnlyDictionary<int, ItemDescriptionResponse>> ReadAsync(ProductionOrder order,
        CancellationToken cancellationToken)
    {
        if (order.Items.Count == 0) return new Dictionary<int, ItemDescriptionResponse>();
        var catalog = await models.ListSewingModelsAsync(cancellationToken);
        var compositions = await models.ListCompositionsAsync(cancellationToken);
        IReadOnlyList<ProductionFabric> fabricList = order.Items.Any(x => x.FabricCode is not null)
            ? await fabrics.ListAsync(cancellationToken)
            : [];
        var norms = await OrderNorms.ReadAsync(db, order.Items.Select(x => x.ModelCode), cancellationToken);
        return order.Items.ToDictionary(item => item.Id.Value, item =>
            Describe(item, catalog, compositions, fabricList,
                item.ModelCode is null ? null : norms.GetValueOrDefault(item.ModelCode)));
    }

    private static ItemDescriptionResponse Describe(ProductionItem item, IReadOnlyList<ProductionModel> catalog,
        IReadOnlyList<ProductionModelComposition> compositions, IReadOnlyList<ProductionFabric> fabrics,
        FabricNormValues? norm)
    {
        var model = catalog.FirstOrDefault(x => item.ProductId is { } id && x.ProductId == id.Value)
                    ?? catalog.FirstOrDefault(x => item.ModelCode is not null
                        && string.Equals(x.Code, item.ModelCode, StringComparison.OrdinalIgnoreCase));
        var composition = compositions.FirstOrDefault(x => item.ProductId is { } id && x.ProductId == id.Value)
                          ?? compositions.FirstOrDefault(x => item.ModelCode is not null
                              && string.Equals(x.ModelCode, item.ModelCode, StringComparison.OrdinalIgnoreCase));
        var fabric = item.FabricCode is null
            ? null
            : fabrics.FirstOrDefault(x => string.Equals(x.Code, item.FabricCode, StringComparison.OrdinalIgnoreCase));
        var layers = (composition?.Lines ?? [])
            .Where(x => x.ArticleId is null || x.ArticleId == item.ArticleId?.Value)
            .Select(x => (Purpose: ModelLayer.PurposeOf(x.Name), Line: x))
            .Where(x => x.Purpose is not null)
            .Select(x => new ItemCompositionRowResponse(x.Purpose!, x.Line.Code, x.Line.Name, null, x.Line.Quantity,
                decimal.Round(x.Line.Quantity * item.Quantity, FabricPlanParts.Decimals), x.Line.Unit));
        var rows = TopRows(item, norm).Concat(layers).ToList();
        var confirmed = composition is { Lines.Count: > 0 } && norm is { IsEmpty: false };
        return new ItemDescriptionResponse(ModelCategory.Of(item.ModelName), item.Season ?? model?.Season, fabric?.Composition,
            fabric?.Density, confirmed, rows);
    }

    /// <summary>One «Верх» row per colour of the norm; without a norm, one row of the main colour.</summary>
    private static IEnumerable<ItemCompositionRowResponse> TopRows(ProductionItem item, FabricNormValues? norm)
    {
        if (string.IsNullOrWhiteSpace(item.FabricCode)) yield break;
        var perItem = FabricPlanParts.For(norm, item.FabricCode, item.MainColor, item.AdditionalColors, 1);
        var plan = FabricPlanParts.For(norm, item.FabricCode, item.MainColor, item.AdditionalColors, item.Quantity);
        if (plan.Count == 0)
        {
            yield return new ItemCompositionRowResponse(Top, item.FabricCode, item.FabricName, item.MainColor, null,
                item.PlannedFabricMeters, "Metre");
            yield break;
        }

        foreach (var part in plan)
            yield return new ItemCompositionRowResponse(Top, item.FabricCode, item.FabricName, part.Color,
                perItem.FirstOrDefault(x => x.ColorKey == part.ColorKey)?.Meters, part.Meters, "Metre");
    }
}
