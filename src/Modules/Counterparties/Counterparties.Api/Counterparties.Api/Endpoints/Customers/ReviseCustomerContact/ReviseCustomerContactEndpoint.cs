using Counterparties.Application.Abstractions.Customers.Views;
using Counterparties.Application.Features.Customers.Commands.SaveCustomerContact;
using Counterparties.Api.Endpoints.Customers.Shared;
using BuildingBlocks.Api.Errors;

namespace Counterparties.Api.Endpoints.Customers.ReviseCustomerContact;

internal static class ReviseCustomerContactEndpoint
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group.MapPut("{contactId:guid}", HandleAsync)
            .WithSummary("Revise customer contact")
            .WithDescription("Admin or Manager, server-owned actor. Customer owner scope enforced; merge is Admin-only. Mutation requestId replays the same payload; revisions protect existing roots.")
            .Produces<CustomerDetail>();

    private static async Task<IResult> HandleAsync(Guid customerId, Guid contactId, SaveCustomerContactRequest request,
        ClaimsPrincipal user, [FromServices] ISender sender, CancellationToken cancellationToken)
    {
        var actor = CustomerActorClaims.Read(user);
        return actor is null ? Results.Forbid() : (await sender.Send(new SaveCustomerContactCommand(customerId,
            contactId,
            request.ExpectedRevision, request.Input, request.RequestId, actor), cancellationToken)).ToHttpResult();
    }
}
