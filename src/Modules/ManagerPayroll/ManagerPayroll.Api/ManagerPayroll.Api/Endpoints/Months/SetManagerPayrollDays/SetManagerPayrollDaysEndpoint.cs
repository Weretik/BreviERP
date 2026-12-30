using ManagerPayroll.Application.Features.Months.Commands.SetPayrollDays;

namespace ManagerPayroll.Api.Endpoints.Months.SetManagerPayrollDays;

internal static class SetManagerPayrollDaysEndpoint
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapPut("{month}/days", HandleAsync).WithName("setManagerPayrollDays")
            .RequireAccessAction(AccessActionAttribute.Edit)
            .WithSummary("Set the working days of a month and the days managers worked")
            .WithDescription("Page access:manager-payroll, action Edit. The fixed part is paid by days worked of working " +
                             "days. 409 for a manager already paid for the month. The same days again change nothing.")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

    private static async Task<IResult> HandleAsync(string month, [FromBody] SetManagerPayrollDaysRequest request,
        [FromServices] ISender sender, CancellationToken cancellationToken) =>
        (await sender.Send(new SetPayrollDaysCommand(month, request.WorkDays,
            request.Managers?.Select(x => new ManagerDaysInput(x.UserId, x.WorkedDays)).ToArray()!), cancellationToken))
        .ToHttpResult();
}
