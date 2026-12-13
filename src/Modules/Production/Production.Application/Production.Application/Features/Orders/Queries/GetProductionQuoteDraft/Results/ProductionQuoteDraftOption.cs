namespace Production.Application.Features.Orders.Queries.GetProductionQuoteDraft.Results;

/// <param name="SewingRate">Null for a manager.</param>
/// <param name="Layers">The extra fabrics of the model for this variant (lining, insulation, fleece), per piece.</param>
public sealed record ProductionQuoteDraftOption(
    long OptionId, string Title, string? FabricCode, string? FabricName, decimal? Retail, decimal? Wholesale,
    decimal? Large, decimal? SewingRate, IReadOnlyList<ProductionQuoteDraftLayer> Layers);
