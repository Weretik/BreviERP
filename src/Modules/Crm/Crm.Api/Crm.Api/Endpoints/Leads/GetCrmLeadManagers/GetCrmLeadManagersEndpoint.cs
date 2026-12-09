using Crm.Application.Features.Leads.Queries.GetLeadManagers;
using Crm.Application.Features.Leads.Shared;
using BuildingBlocks.Api.Errors;

namespace Crm.Api.Endpoints.Leads.GetCrmLeadManagers;

internal static class GetCrmLeadManagersEndpoint
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapGet("managers", HandleAsync).WithName("getCrmLeadManagers")
            .WithSummary("Get CRM lead managers")
            .WithDescription("Requires access:leads (view). Active (not blocked) users with the Manager role, by name: the choice of «Менеджер» in the leads table.")
            .Produces<IReadOnlyList<LeadManagerResponse>>();

    private static async Task<IResult> HandleAsync([FromServices] ISender sender, CancellationToken cancellationToken) =>
        (await sender.Send(new GetLeadManagersQuery(), cancellationToken)).ToHttpResult();
}
