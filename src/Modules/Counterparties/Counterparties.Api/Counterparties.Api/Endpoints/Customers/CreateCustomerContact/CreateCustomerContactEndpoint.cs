using Counterparties.Application.Abstractions.Customers.Views;
using Counterparties.Application.Features.Customers.Commands.SaveCustomerContact;
using Counterparties.Api.Endpoints.Customers.Shared;
using BuildingBlocks.Api.Errors;

namespace Counterparties.Api.Endpoints.Customers.CreateCustomerContact;

internal static class CreateCustomerContactEndpoint
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group.MapPost("", HandleAsync)
            .WithSummary("Create customer contact")
            .WithDescription("Action Edit of «Контрагенти» («Змінювати картки, контакти, нотатки й файли»), server-owned actor. Customer owner scope enforced; merge is Admin-only. Mutation requestId replays the same payload; revisions protect existing roots.")
            .RequireAccessAction(AccessActionAttribute.Edit)
            .Produces<CustomerDetail>();

    private static async Task<IResult> HandleAsync(Guid customerId, SaveCustomerContactRequest request,
        ClaimsPrincipal user,
        [FromServices] ISender sender, CancellationToken cancellationToken)
    {
        var actor = CustomerActorClaims.Read(user);
        return actor is null ? Results.Forbid() : (await sender.Send(new SaveCustomerContactCommand(customerId, null,
            request.ExpectedRevision, request.Input, request.RequestId, actor), cancellationToken)).ToHttpResult();
    }
}
