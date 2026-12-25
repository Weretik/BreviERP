namespace Warehouse.Application.Features.Stock.Shared.Issues;

/// <summary>A fabric and colour the item used that its plan does not have (WH-D74).</summary>
/// <param name="Layer">Upper, Lining, Insulation or Fleece; null when the item has no plan and the record names none.</param>
/// <param name="Replaces">«Заміна» of a planned fabric of the same layer; false when the plan has no such layer.</param>
/// <param name="PlanFabricCode">The planned fabric it replaced; null when it could be any of several.</param>
/// <param name="Consumed">Issued minus returned.</param>
/// <param name="Overuse">Used beyond what was left of the replaced plan; adds to the overuse of the parts.</param>
public sealed record ItemOutsideFabricResponse(
    string FabricCode,
    string FabricName,
    string Color,
    string ColorKey,
    string? Layer,
    bool Replaces,
    string? PlanFabricCode,
    string? PlanColorKey,
    decimal Issued,
    decimal Returned,
    decimal Consumed,
    decimal Overuse);
