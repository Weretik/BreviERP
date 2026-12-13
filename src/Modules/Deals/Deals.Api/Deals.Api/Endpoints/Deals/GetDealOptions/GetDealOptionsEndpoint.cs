using Deals.Application.Features.Deals.Queries.GetDealOptions;

namespace Deals.Api.Endpoints.Deals.GetDealOptions;

internal static class GetDealOptionsEndpoint
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapGet("options", HandleAsync).WithName("getDealOptions")
            .WithSummary("Names already used in deals")
            .WithDescription("«Угоди» (DEAL-002 R-06), page access:deals. Distinct responsible, funnel and stage " +
                             "names in use, each sorted, at most 200: suggestions of the deal form and the stage filter.")
            .Produces<DealOptionsDto>();

    private static async Task<IResult> HandleAsync([FromServices] ISender sender, CancellationToken cancellationToken) =>
        (await sender.Send(new GetDealOptionsQuery(), cancellationToken)).ToHttpResult();
}
