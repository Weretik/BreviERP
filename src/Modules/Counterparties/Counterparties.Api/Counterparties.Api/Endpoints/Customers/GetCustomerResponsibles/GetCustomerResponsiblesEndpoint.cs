using Counterparties.Application.Abstractions.Customers.Staff;
using Counterparties.Application.Features.Customers.Queries.GetCustomerResponsibles;

namespace Counterparties.Api.Endpoints.Customers.GetCustomerResponsibles;

/// <summary>
/// The list of «Відповідальний менеджер» for the client form (CP-002 R-10). A cheap signed-in read under the global soft
/// limit.
/// </summary>
internal static class GetCustomerResponsiblesEndpoint
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group.MapGet("responsibles", HandleAsync)
            .WithSummary("List possible client responsibles")
            .WithDescription("Active Brevi staff with the role Manager or Admin, by name, for «Відповідальний менеджер» of a client.")
            .Produces<IReadOnlyList<CustomerStaffMember>>();

    private static async Task<IResult> HandleAsync([FromServices] ISender sender, CancellationToken cancellationToken) =>
        Results.Ok(await sender.Send(new GetCustomerResponsiblesQuery(), cancellationToken));
}
