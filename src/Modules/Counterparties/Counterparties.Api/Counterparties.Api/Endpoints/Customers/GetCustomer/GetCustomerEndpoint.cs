using Counterparties.Application.Abstractions.Customers.Views;
using Counterparties.Api.Access;
using Counterparties.Application.Features.Customers.Queries.GetCustomer;
using BuildingBlocks.Api.Errors;

namespace Counterparties.Api.Endpoints.Customers.GetCustomer;

internal static class GetCustomerEndpoint
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group.MapGet("{customerId:guid}", HandleAsync)
            .WithSummary("Get customer")
            .WithDescription("Admin or Manager, server-owned actor. Customer owner scope enforced; merge is Admin-only. Mutation requestId replays the same payload; revisions protect existing roots.")
            .Produces<CustomerDetail>();

    private static async Task<IResult> HandleAsync(Guid customerId, ClaimsPrincipal user, [FromServices] ISender sender,
        CancellationToken cancellationToken)
    {
        var actor = CustomerActorClaims.Read(user);
        return actor is null ? Results.Forbid() : (await sender.Send(new GetCustomerQuery(customerId, actor),
            cancellationToken)).ToHttpResult();
    }
}
