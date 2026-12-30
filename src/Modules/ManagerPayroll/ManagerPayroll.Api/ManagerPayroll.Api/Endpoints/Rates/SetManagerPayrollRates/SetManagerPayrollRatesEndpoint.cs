using ManagerPayroll.Application.Features.Rates.Commands.SetPayrollRates;

namespace ManagerPayroll.Api.Endpoints.Rates.SetManagerPayrollRates;

internal static class SetManagerPayrollRatesEndpoint
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapPut("rates", HandleAsync).WithName("setManagerPayrollRates")
            .RequireAccessAction(AccessActionAttribute.Edit)
            .WithSummary("Set the managers' rates from a month on")
            .WithDescription("Page access:manager-payroll, action Edit. The rates are the same for every manager and apply " +
                             "from the month until later ones; paid salaries keep theirs. The same rates again change nothing.")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status409Conflict);

    private static async Task<IResult> HandleAsync([FromBody] SetManagerPayrollRatesRequest request,
        [FromServices] ISender sender, CancellationToken cancellationToken) =>
        (await sender.Send(new SetPayrollRatesCommand(request.FromMonth, request.CommissionPercent, request.FixedAmount),
            cancellationToken)).ToHttpResult();
}
