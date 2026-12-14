using Warehouse.Application.Features.Stock.Commands.ReturnItemFabric;
using Warehouse.Application.Features.Stock.Shared;
using Warehouse.Application.Features.Stock.Shared.Plans;
using BuildingBlocks.Api.Errors;

namespace Warehouse.Api.Endpoints.OrderItemFabric.ReturnItemFabric;

/// <summary>«Повернути на склад» from the item tab «Тканина».</summary>
internal static class ReturnItemFabricEndpoint
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapPost("{id:int}/items/{itemId:int}/fabric-returns", HandleAsync).WithName("returnItemFabric")
            .WithSummary("«Повернення на склад»: unused fabric of an item comes back to its pair")
            .WithDescription("Admin and the head of the workshop; the order may be closed. Never more than the item got of that pair and did not return yet (400). The operationId makes a repeat return nothing twice. Returns the item's «Тканина».")
            .RequireAccessAction(AccessActionAttribute.Edit)
            .Produces<ProductionItemFabricResponse>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound);

    private static async Task<IResult> HandleAsync(int id, int itemId, ReturnItemFabricInput input, ClaimsPrincipal user,
        [FromServices] ISender sender, CancellationToken cancellationToken) =>
        user.WarehouseActor() is { } actor
            ? (await sender.Send(new ReturnItemFabricCommand(actor, id, itemId, input), cancellationToken)).ToHttpResult()
            : Results.Forbid();
}
