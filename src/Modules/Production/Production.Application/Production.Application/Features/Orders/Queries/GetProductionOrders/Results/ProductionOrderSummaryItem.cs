namespace Production.Application.Features.Orders.Queries.GetProductionOrders.Results;

/// <summary>
/// An item of a list row, in the order of the card: the model (code and name), its pieces and current stage, the fabric, the colours
/// (main first), the kinds of its «нанесення» («Embroidery», «Print»), the pieces shipped and whether the shipment of an
/// old order is unconfirmed (stage «Фактично відвантажено» without a shipment, PRD-D76).
/// </summary>
public sealed record ProductionOrderSummaryItem(string? ModelCode, string ModelName, int Quantity, string Stage, string? FabricName,
    string MainColor, IReadOnlyList<string> AdditionalColors, IReadOnlyList<string> Applications, int ShippedQuantity = 0,
    bool ShipmentUnconfirmed = false);
