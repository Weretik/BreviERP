using Warehouse.Application.Features.Stock.Shared.Issues;

namespace Warehouse.Application.Features.Stock.Shared.Plans;

/// <summary>Tab «Тканина» of an item: plan by part, issues, and whether the person may issue.</summary>
/// <param name="PlanVersion">Version of the saved plan; 0 while the plan follows today's norm (no issue yet).</param>
/// <param name="PlanMissing">Why there is no plan; additional fabric may still be issued.</param>
/// <param name="CanIssue">The person may move stock and the order is open.</param>
/// <param name="Cut">Products cut by the issues not reversed, at most the quantity.</param>
/// <param name="Returned">Metres of every pair returned to the stock from the item.</param>
/// <param name="Pairs">Every pair the item got: issued, returned and used; «Повернути на склад» offers those with metres left.</param>
/// <param name="Outside">Used fabrics the plan does not have, a row per fabric, colour and layer: «Заміна» or beyond the plan (WH-D74).</param>
/// <param name="CanReturn">The person may return fabric to the stock (the order may be closed).</param>
public sealed record ProductionItemFabricResponse(
    int OrderId,
    int ItemId,
    int OrderNumber,
    string ClientName,
    string ModelName,
    int OrderVersion,
    bool IsOpen,
    string? FabricCode,
    string? FabricName,
    int Quantity,
    bool HasNorm,
    int PlanVersion,
    string? PlanMissing,
    IReadOnlyList<FabricPlanPartResponse> Plan,
    decimal Issued,
    IReadOnlyList<FabricIssueResponse> Issues,
    bool CanIssue,
    int Cut,
    decimal Returned,
    IReadOnlyList<ItemPairFlowResponse> Pairs,
    bool CanReturn,
    IReadOnlyList<ItemOutsideFabricResponse> Outside);

/// <param name="Consumed">Issued minus returned: what may still come back.</param>
public sealed record ItemPairFlowResponse(string FabricCode, string ColorKey, string Color, decimal Issued,
    decimal Returned, decimal Consumed);
