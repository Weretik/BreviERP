using Production.Application.Features.Orders.Shared.Responses;
using Production.Application.Features.Orders.Commands.ConfirmProductionShipment;
using BuildingBlocks.Api.Errors;

namespace Production.Api.Endpoints.Orders.ConfirmProductionShipment;

/// <summary>«Вказати кількість» of an old «Фактично відвантажено» (PRD-D78).</summary>
internal static class ConfirmProductionShipmentEndpoint
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapPost("{id:int}/items/{itemId:int}/shipments/confirm", HandleAsync)
            .WithName("confirmProductionShipment")
            .WithSummary("Give an old «Фактично відвантажено» without pieces its real quantity")
            .WithDescription("Only while the item is shipped by its stage and no shipment is on record; 409 otherwise. The stage stays and no stock moves.")
            .Produces<ProductionOrderResponse>();

    private static async Task<IResult> HandleAsync(int id, int itemId, ConfirmProductionShipmentInput input,
        ClaimsPrincipal user, [FromServices] ISender sender, CancellationToken cancellationToken) =>
        user.Actor() is { } actor
            ? (await sender.Send(new ConfirmProductionShipmentCommand(actor, id, itemId, input),
                cancellationToken)).ToHttpResult()
            : Results.Forbid();
}
