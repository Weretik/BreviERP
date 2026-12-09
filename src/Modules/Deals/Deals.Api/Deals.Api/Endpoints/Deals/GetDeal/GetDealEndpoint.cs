using Deals.Application.Features.Deals.Queries.GetDeal;

namespace Deals.Api.Endpoints.Deals.GetDeal;

internal static class GetDealEndpoint
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapGet("{id:guid}", HandleAsync).WithName("getDeal")
            .WithSummary("One deal with its lines")
            .WithDescription("«Угоди» (DEAL-001), page access:deals. Every field of the deal and its lines in order; " +
                             "404 when there is no such deal.")
            .Produces<DealDetailDto>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound);

    private static async Task<IResult> HandleAsync(Guid id, [FromServices] ISender sender,
        CancellationToken cancellationToken) =>
        (await sender.Send(new GetDealQuery(id), cancellationToken)).ToHttpResult();
}
