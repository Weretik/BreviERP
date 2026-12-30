using Deals.Application.Features.Sales.Queries.GetMonthSales;

namespace Deals.Api.Endpoints.Sales.GetMonthSales;

/// <summary>«Продажі за місяць» of «Робочий стіл» (DEAL-004 R-05).</summary>
internal static class GetMonthSalesEndpoint
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapGet("", HandleAsync).WithName("getMonthSales")
            .WithSummary("Sales of a month by manager")
            .WithDescription("Page access:deals. month is yyyy-MM. A sale is a deal with a prepayment day, not failed, in " +
                             "UAH; it belongs to the Kyiv month of its opening date and counts with its sum without the " +
                             "retro bonus. Answers the managers' figures and the sales of the month and the twelve months " +
                             "of its year. Every manager's sales are shown to everyone with the page.")
            .Produces<MonthSalesDto>()
            .ProducesProblem(StatusCodes.Status400BadRequest);

    private static async Task<IResult> HandleAsync([FromQuery] string month, [FromServices] ISender sender,
        CancellationToken cancellationToken) =>
        (await sender.Send(new GetMonthSalesQuery(month), cancellationToken)).ToHttpResult();
}
