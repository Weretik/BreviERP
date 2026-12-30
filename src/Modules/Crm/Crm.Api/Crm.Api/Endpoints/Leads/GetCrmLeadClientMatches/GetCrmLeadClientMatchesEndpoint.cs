using BuildingBlocks.Api.Errors;
using Crm.Application.Features.Leads.Queries.GetLeadClientMatches;
using Crm.Application.Features.Leads.Shared;

namespace Crm.Api.Endpoints.Leads.GetCrmLeadClientMatches;

internal static class GetCrmLeadClientMatchesEndpoint
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapGet("{id:long}/client-matches", HandleAsync).WithName("getCrmLeadClientMatches")
            .WithSummary("Get client cards similar to a CRM lead")
            .WithDescription("Requires access:leads (view). Client cards that may already be the lead's company, by ЄДРПОУ (`taxCode`), KeepinCRM, phone, e-mail and name, the surest first; merged cards are not listed. Also what the card will take from the lead and whether a responsible manager must be chosen. Nothing is changed.")
            .Produces<LeadClientMatchesResponse>();

    private static async Task<IResult> HandleAsync(long id, string? taxCode, [FromServices] ISender sender,
        CancellationToken cancellationToken) =>
        (await sender.Send(new GetLeadClientMatchesQuery(id, taxCode), cancellationToken)).ToHttpResult();
}
