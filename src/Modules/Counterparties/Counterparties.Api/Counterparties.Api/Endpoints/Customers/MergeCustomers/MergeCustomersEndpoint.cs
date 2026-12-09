using Counterparties.Application.Abstractions.Customers.Views;
using Counterparties.Api.Access;
using Counterparties.Application.Features.Customers.Commands.MergeCustomers;
using BuildingBlocks.Api.Errors;

namespace Counterparties.Api.Endpoints.Customers.MergeCustomers;

internal static class MergeCustomersEndpoint
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group.MapPost("{customerId:guid}/merge", HandleAsync)
            .WithSummary("Merge customers")
            .WithDescription("Admin or Manager, server-owned actor. Customer owner scope enforced; merge is Admin-only. Mutation requestId replays the same payload; revisions protect existing roots.")
            .RequireAuthorization(new AuthorizeAttribute { Roles = "Admin" })
            .Produces<CustomerDetail>();

    private static async Task<IResult> HandleAsync(Guid customerId, MergeCustomersRequest request, ClaimsPrincipal user,
        [FromServices] ISender sender, CancellationToken cancellationToken)
    {
        var actor = CustomerActorClaims.Read(user);
        return actor is null ? Results.Forbid() : (await sender.Send(new MergeCustomersCommand(customerId,
            request.VictimId, request.ExpectedRevision, request.VictimRevision, request.Reason, request.RequestId,
                actor), cancellationToken)).ToHttpResult();
    }
}
