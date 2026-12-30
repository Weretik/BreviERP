using System.Security.Claims;
using ManagerPayroll.Application.Features.Payouts.Commands.CancelPayout;

namespace ManagerPayroll.Api.Endpoints.Payouts.CancelManagerPayout;

internal static class CancelManagerPayoutEndpoint
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapDelete("payouts/{id:guid}", HandleAsync).WithName("cancelManagerPayout")
            .RequireAccessAction(AccessActionAttribute.Delete)
            .WithSummary("Cancel a paid salary")
            .WithDescription("Page access:manager-payroll, action Delete. The month of the manager is counted live again and " +
                             "the expense in «Бухгалтерія» is voided. An already cancelled payout answers 204.")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status409Conflict);

    private static async Task<IResult> HandleAsync(Guid id, ClaimsPrincipal user, [FromServices] ISender sender,
        CancellationToken cancellationToken) =>
        (await sender.Send(new CancelPayoutCommand(id, user.ActorName()), cancellationToken)).ToHttpResult();
}
