using Counterparties.Application.Abstractions.Customers.Views;
using Counterparties.Api.Access;
using Counterparties.Application.Features.Customers.Commands.ReviseCustomer;
using BuildingBlocks.Api.Errors;

namespace Counterparties.Api.Endpoints.Customers.ReviseCustomer;

internal static class ReviseCustomerEndpoint
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group.MapPut("{customerId:guid}", HandleAsync)
            .WithSummary("Revise customer")
            .WithDescription("Admin or Manager, server-owned actor. Customer owner scope enforced; merge is Admin-only. Mutation requestId replays the same payload; revisions protect existing roots.")
            .Produces<CustomerDetail>();

    private static async Task<IResult> HandleAsync(Guid customerId, ReviseCustomerRequest request, ClaimsPrincipal user,
        [FromServices] ISender sender, CancellationToken cancellationToken)
    {
        var actor = CustomerActorClaims.Read(user);
        return actor is null ? Results.Forbid() : (await sender.Send(new ReviseCustomerCommand(customerId,
            request.ExpectedRevision, request.Input, request.Active, request.RequestId, actor),
                cancellationToken)).ToHttpResult();
    }
}
