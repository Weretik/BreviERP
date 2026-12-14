using Deals.Application.Features.Deals.Queries.GetDealLinks;
using Deals.Contracts.Links;

namespace Deals.Api.Endpoints.Deals.GetDealLinks;

/// <summary>Records linked to a deal, read before «Видалити» (DEAL-003 R-08).</summary>
internal static class GetDealLinksEndpoint
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapGet("{id:guid}/links", HandleAsync).WithName("getDealLinks")
            .WithSummary("Records linked to a deal")
            .WithDescription("Page access:deals. The kinds of records other modules link to the deal (payments, " +
                             "production orders) with their counts, only those above zero, so the delete dialog can " +
                             "warn. Empty while no module links records to deals. 404 when there is no such deal.")
            .Produces<IReadOnlyList<DealLinkCount>>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound);

    private static async Task<IResult> HandleAsync(Guid id, [FromServices] ISender sender,
        CancellationToken cancellationToken) =>
        (await sender.Send(new GetDealLinksQuery(id), cancellationToken)).ToHttpResult();
}
