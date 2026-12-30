using BuildingBlocks.Api.Errors;
using Crm.Application.Features.Leads.Queries.GetCustomerLeads;
using Crm.Application.Features.Leads.Shared;

namespace Crm.Api.Endpoints.Leads.GetCrmLeadsByCustomer;

internal static class GetCrmLeadsByCustomerEndpoint
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapGet("by-customer/{customerId:guid}", HandleAsync).WithName("getCrmLeadsByCustomer")
            .WithSummary("Get CRM leads that became a client")
            .WithDescription("Requires access:leads (view). The leads converted to this client, or to a client merged into it, with the note and the calls; the last converted first.")
            .Produces<IReadOnlyList<CustomerLeadResponse>>();

    private static async Task<IResult> HandleAsync(Guid customerId, [FromServices] ISender sender,
        CancellationToken cancellationToken) =>
        (await sender.Send(new GetCustomerLeadsQuery(customerId), cancellationToken)).ToHttpResult();
}
