using Production.Application.Features.FabricNorms.Shared;
namespace Production.Application.Features.Orders.Queries.GetProductionQuoteDraft.Results;

/// <param name="Norm">The workshop norm of the model; null when there is none.</param>
/// <param name="Season">The Catalog season of the model, saved with the item; null when the model card has none.</param>
public sealed record ProductionQuoteDraftItem(
    long QuoteItemId, string Name, string? ModelCode, FabricNormInput? Norm,
    IReadOnlyList<ProductionQuoteDraftOption> Options, string? Season);
