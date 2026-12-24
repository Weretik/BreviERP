namespace Production.Application.Features.Orders.Queries.GetProductionOrders.Results;

/// <summary>
/// An item of a list row, in the order of the card: the model (code and name), its pieces and current stage, the fabric, the colours
/// (main first), the kinds of its «нанесення» («Embroidery», «Print»), the pieces shipped and whether the shipment of an
/// old order is unconfirmed (stage «Фактично відвантажено» without a shipment, PRD-D76). For those who see «Робота»: the pieces sewn and cut
/// beyond the item's quantity and why (PRD-D82); zero and empty for the rest.
/// </summary>
public sealed record ProductionOrderSummaryItem(string? ModelCode, string ModelName, int Quantity, string Stage, string? FabricName,
    string MainColor, IReadOnlyList<string> AdditionalColors, IReadOnlyList<string> Applications,
    IReadOnlyList<string> OverPlanReasons, int ShippedQuantity = 0,
    bool ShipmentUnconfirmed = false, int OverPlanSewn = 0, int OverPlanCut = 0);
