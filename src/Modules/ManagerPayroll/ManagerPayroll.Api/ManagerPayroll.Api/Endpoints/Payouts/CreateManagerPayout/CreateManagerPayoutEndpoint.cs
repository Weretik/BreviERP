using System.Security.Claims;
using ManagerPayroll.Application.Features.Payouts.Commands.CreatePayout;

namespace ManagerPayroll.Api.Endpoints.Payouts.CreateManagerPayout;

internal static class CreateManagerPayoutEndpoint
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapPost("{month}/payouts", HandleAsync).WithName("createManagerPayout")
            .RequireAccessAction(AccessActionAttribute.Create)
            .WithSummary("Mark a manager's salary of a month as paid")
            .WithDescription("Page access:manager-payroll, action Create. Freezes the salary with its deals and writes one " +
                             "expense in «Бухгалтерія». A repeat with the same requestId changes nothing; 409 when the " +
                             "manager is paid already, the sum changed or the requestId came with other data.")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

    private static async Task<IResult> HandleAsync(string month, [FromBody] CreateManagerPayoutRequest request,
        ClaimsPrincipal user, [FromServices] ISender sender, CancellationToken cancellationToken) =>
        (await sender.Send(new CreatePayoutCommand(request.RequestId, month, request.UserId, request.AccountId,
            request.CategoryId, request.PaidOn, request.ExpectedAmount, user.ActorName()), cancellationToken))
        .ToHttpResult();
}
