using Production.Application.Features.Work.Shared;
using Production.Application.Features.Work.Commands.VoidProductionWork;
using BuildingBlocks.Api.Errors;

namespace Production.Api.Endpoints.Work.VoidProductionWork;

/// <summary>Cancels a work record with a reason.</summary>
internal static class VoidProductionWorkEndpoint
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapPost("work/{workId:int}/void", HandleAsync).WithName("voidProductionWork")
            .WithSummary("Cancels a work record with a reason")
            .RequireAccessAction(AccessActionAttribute.Edit)
            .Produces<ProductionItemWorkResponse>();

    private static async Task<IResult> HandleAsync(int workId, VoidProductionWorkInput input, ClaimsPrincipal user,
        [FromServices] ISender sender, CancellationToken cancellationToken) =>
        user.Actor() is { } actor
            ? (await sender.Send(new VoidProductionWorkCommand(actor, workId, input), cancellationToken)).ToHttpResult()
            : Results.Forbid();
}
