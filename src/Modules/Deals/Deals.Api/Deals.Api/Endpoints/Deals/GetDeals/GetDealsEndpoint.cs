using Deals.Application.Features.Deals.Queries.GetDeals;

namespace Deals.Api.Endpoints.Deals.GetDeals;

internal static class GetDealsEndpoint
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapGet("", HandleAsync).WithName("getDeals")
            .WithSummary("A page of deals, newest opened first")
            .WithDescription("«Угоди» (DEAL-001), page access:deals. Filters combine: words of the deal title or client " +
                             "name (search), the stage exactly as KeepinCRM names it (stage) and the public id of a " +
                             "client of «Клієнти» (customerId). Read-only: deals come from KeepinCRM.")
            .Produces<DealsPageDto>()
            .ProducesProblem(StatusCodes.Status400BadRequest);

    private static async Task<IResult> HandleAsync(
        [FromServices] ISender sender,
        CancellationToken cancellationToken,
        int page = 1,
        int pageSize = GetDealsQuery.DefaultPageSize,
        string? search = null,
        string? stage = null,
        Guid? customerId = null) =>
        (await sender.Send(new GetDealsQuery(page, pageSize, search, stage, customerId), cancellationToken))
        .ToHttpResult();
}
