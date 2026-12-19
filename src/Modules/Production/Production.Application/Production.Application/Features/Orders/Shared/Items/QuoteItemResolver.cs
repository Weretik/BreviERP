using Production.Application.Abstractions;
using Production.Domain.FabricNorms;
using Production.Domain.Orders;
using Production.Domain.Orders.Enums;
using Production.Application.Abstractions.Materials;
using Production.Application.Abstractions.Sales;

namespace Production.Application.Features.Orders.Shared.Items;

/// <summary>
/// Turns the КП items into what the workshop copies: model and fabric codes, the Catalog season, the sewing rate of the
/// fabric variant and the workshop norm. Catalog costs are read once per model; the models, fabrics and workshop norms
/// once per request. A rate of 0 is «not set», never a rate (правка 19.12).
/// </summary>
public sealed class QuoteItemResolver(IProductionDbContext db, IProductionModelReader models,
    IProductionFabricReader fabrics)
{
    private readonly Dictionary<int, ProductionModelCosts?> _costs = [];
    private Dictionary<int, ProductionFabric>? _fabrics;
    private Dictionary<string, ModelFabricNorm>? _norms;
    private IReadOnlyList<ProductionModel>? _models;

    public async Task<ResolvedQuoteItem> ResolveAsync(ProductionQuoteItem item, CancellationToken cancellationToken)
    {
        ProductionModelCosts? costs = null;
        if (item.ProductId is { } productId)
        {
            if (!_costs.TryGetValue(productId, out costs))
                _costs[productId] = costs = await models.ReadCostsAsync(productId, cancellationToken);
        }

        _fabrics ??= (await fabrics.ListAsync(cancellationToken)).ToDictionary(x => x.Id);
        var code = costs?.ModelCode ?? (item.ProductId is null ? null : item.Code);
        var normalized = string.IsNullOrWhiteSpace(code) ? null : ModelFabricNorm.NormalizeCode(code);
        _norms ??= await db.FabricNorms.AsNoTracking().ToDictionaryAsync(x => x.ModelCode, cancellationToken);
        var norm = normalized is null ? null : _norms.GetValueOrDefault(normalized);
        _models ??= await models.ListSewingModelsAsync(cancellationToken);
        var season = Season(_models, item.ProductId, normalized);
        var options = item.Options.Select(option =>
        {
            var fabric = option.FabricId is { } id ? _fabrics.GetValueOrDefault(id) : null;
            var rate = SewingRate(costs, option.ArticleId);
            return new ResolvedQuoteOption(option, fabric?.Code, fabric?.Name ?? option.Title,
                rate is { } value ? decimal.Round(value, 2) : null);
        }).ToArray();
        return new ResolvedQuoteItem(item, normalized, norm?.Values, options, season);
    }

    /// <summary>
    /// The rate of the variant; for a variant without its own (a fabric added in the КП, or 0 on the card), the one
    /// rate every calculated variant of the model shares, since the seamstress' work does not depend on the fabric.
    /// </summary>
    private static decimal? SewingRate(ProductionModelCosts? costs, long? articleId)
    {
        if (costs is null) return null;
        if (articleId is { } article && costs.SewingRates.GetValueOrDefault(article) is > 0 and var own) return own;
        var shared = costs.SewingRates.Values.OfType<decimal>().Where(x => x > 0).Distinct().ToList();
        return shared.Count == 1 ? shared[0] : null;
    }

    private static string? Season(IReadOnlyList<ProductionModel> catalog, int? productId, string? code) =>
        (catalog.FirstOrDefault(x => productId is { } id && x.ProductId == id)
         ?? catalog.FirstOrDefault(x => code is not null
                                        && string.Equals(x.Code, code, StringComparison.OrdinalIgnoreCase)))?.Season;
}

/// <param name="Season">The Catalog season of the model; null when the card has none.</param>
public sealed record ResolvedQuoteItem(
    ProductionQuoteItem Item, string? ModelCode, FabricNormValues? Norm, IReadOnlyList<ResolvedQuoteOption> Options,
    string? Season = null);

public sealed record ResolvedQuoteOption(ProductionQuoteOption Option, string? FabricCode, string FabricName,
    decimal? SewingRate)
{
    public decimal? Price(ReportPriceTier tier) => tier switch
    {
        ReportPriceTier.Retail => Option.Retail,
        ReportPriceTier.Wholesale => Option.Wholesale,
        _ => Option.Large
    };
}
