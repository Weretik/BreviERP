namespace Production.Application.Features.Orders.Queries.GetProductionQuoteDraft.Results;

/// <summary>An extra fabric of the model (lining, insulation, fleece): what one piece takes of it.</summary>
/// <param name="Purpose">Підкладка, Утеплювач or Фліс.</param>
/// <param name="PerItem">Metres of this fabric for one piece.</param>
public sealed record ProductionQuoteDraftLayer(string Purpose, string? Code, string? Name, decimal PerItem);
