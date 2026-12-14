using Production.Application.Features.Work.Shared;
using Production.Application.Features.Work.Commands.RecalculateProductionWork;
using BuildingBlocks.Api.Errors;

namespace Production.Api.Endpoints.Work.RecalculateProductionWork;

/// <summary>«Перерахувати за новою розцінкою»: records of open months take the item's current rate.</summary>
internal static class RecalculateProductionWorkEndpoint
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapPost("orders/{id:int}/items/{itemId:int}/work/recalculate", HandleAsync)
            .WithName("recalculateProductionWork")
            .WithSummary("«Перерахувати»: work of an item in open payroll months takes the item's current sewing rate")
            .WithDescription("Admin and the head of the workshop, on an order that is not deleted. Records of closed payroll months keep their rate; cancelled records are left alone. A repeat finds nothing to change and returns the same «Робота». 409 when the item has no rate.")
            .RequireAccessAction(AccessActionAttribute.Edit)
            .Produces<ProductionItemWorkResponse>()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

    private static async Task<IResult> HandleAsync(int id, int itemId, ClaimsPrincipal user,
        [FromServices] ISender sender, CancellationToken cancellationToken) =>
        user.Actor() is { } actor
            ? (await sender.Send(new RecalculateProductionWorkCommand(actor, id, itemId), cancellationToken)).ToHttpResult()
            : Results.Forbid();
}
