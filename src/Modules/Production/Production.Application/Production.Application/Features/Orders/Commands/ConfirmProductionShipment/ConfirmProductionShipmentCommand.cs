using Production.Application.Features.Orders.Shared.Access;
using Production.Application.Features.Orders.Shared.Responses;

namespace Production.Application.Features.Orders.Commands.ConfirmProductionShipment;

/// <summary>«Вказати кількість»: the old shipment of an item gets its real pieces; no new shipment, no second write-off.</summary>
public sealed record ConfirmProductionShipmentCommand(
    ProductionActor Actor, int OrderId, int ItemId, ConfirmProductionShipmentInput Input)
    : ICommand<Result<ProductionOrderResponse>>;
