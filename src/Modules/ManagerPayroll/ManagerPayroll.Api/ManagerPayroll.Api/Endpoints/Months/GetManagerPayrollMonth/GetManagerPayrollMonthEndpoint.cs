using ManagerPayroll.Application.Features.Months.Queries.GetPayrollMonth;

namespace ManagerPayroll.Api.Endpoints.Months.GetManagerPayrollMonth;

internal static class GetManagerPayrollMonthEndpoint
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapGet("{month}", HandleAsync).WithName("getManagerPayrollMonth")
            .WithSummary("Managers' salary of a month with the deals it is counted from")
            .WithDescription("Page access:manager-payroll. month is yyyy-MM. The commission is a percent of each sale of the " +
                             "month (a deal with a prepayment, by its opening date) without the retro bonus, the fixed part " +
                             "follows the days worked. A paid manager is shown as paid. leftOut lists the other deals of " +
                             "the month with the reason.")
            .Produces<ManagerPayrollMonthDto>()
            .ProducesProblem(StatusCodes.Status400BadRequest);

    private static async Task<IResult> HandleAsync(string month, [FromServices] ISender sender,
        CancellationToken cancellationToken) =>
        (await sender.Send(new GetPayrollMonthQuery(month), cancellationToken)).ToHttpResult();
}
