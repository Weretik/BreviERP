using ManagerPayroll.Application.Features.Rates.Queries.GetPayrollRates;

namespace ManagerPayroll.Api.Endpoints.Rates.GetManagerPayrollRates;

internal static class GetManagerPayrollRatesEndpoint
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapGet("rates", HandleAsync).WithName("getManagerPayrollRates")
            .WithSummary("Managers' rates with the month each starts in")
            .WithDescription("Page access:manager-payroll. Newest first; an empty list means the default 4 % and 2000 UAH.")
            .Produces<IReadOnlyList<ManagerPayrollRatesDto>>();

    private static async Task<IResult> HandleAsync([FromServices] ISender sender, CancellationToken cancellationToken) =>
        (await sender.Send(new GetPayrollRatesQuery(), cancellationToken)).ToHttpResult();
}
