namespace Production.Application.Features.Work.Shared;

/// <summary>«Робота» of an item: how much is sewn and cut of the plan, and every record.</summary>
/// <param name="CannotRecord">Why work cannot be recorded now, or null when it can.</param>
/// <param name="StaleRateRows">Records of open payroll months whose rate differs from the item's rate (PRD-D71).</param>
/// <param name="ClosedRateRows">Records of closed months with another rate: they keep it (PRD-D72).</param>
/// <param name="OverPlanSewn">Pieces sewn beyond the item's quantity (PRD-D82).</param>
/// <param name="OverPlanCut">Pieces cut beyond the item's quantity.</param>
/// <param name="OverPlanReasons">Why, each reason once; empty when an old excess has none.</param>
/// <param name="CanRecalculate">The person may «Перерахувати» the stale records.</param>
public sealed record ProductionItemWorkResponse(
    int OrderId,
    int ItemId,
    int OrderNumber,
    string ModelName,
    int Quantity,
    decimal? SewingRate,
    int Sewn,
    int Cut,
    int OverPlanSewn,
    int OverPlanCut,
    IReadOnlyList<string> OverPlanReasons,
    IReadOnlyList<ProductionWorkResponse> Rows,
    bool CanRecord,
    string? CannotRecord,
    int StaleRateRows,
    int ClosedRateRows,
    bool CanRecalculate);
