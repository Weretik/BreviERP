using Counterparties.Application.Abstractions.Customers.Views;
using Counterparties.Application.Features.Customers.Commands.RemoveLegalEntity;

namespace Counterparties.Api.Endpoints.CustomerNames.DeleteLegalEntity;

/// <summary>A cheap signed-in write under the global soft limit; the requestId journal makes a repeat return the first answer.</summary>
internal static class DeleteLegalEntityEndpoint
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group.MapDelete("legal-entities/{legalEntityId:guid}", HandleAsync)
            .WithSummary("Delete customer legal entity")
            .WithDescription("Action Edit of «Контрагенти»; Admin or Manager (owned clients). Deals, payments and shipments keep the name and code they were made with; the oldest other entity becomes primary. requestId replays the same answer.")
            .RequireAccessAction(AccessActionAttribute.Edit)
            .Produces<CustomerDetail>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

    private static async Task<IResult> HandleAsync(Guid customerId, Guid legalEntityId, [FromQuery] Guid requestId,
        [FromQuery] long expectedRevision, ClaimsPrincipal user, [FromServices] ISender sender,
        CancellationToken cancellationToken)
    {
        var actor = CustomerActorClaims.Read(user);
        return actor is null
            ? Results.Forbid()
            : (await sender.Send(new RemoveLegalEntityCommand(customerId, legalEntityId, expectedRevision, requestId, actor),
                cancellationToken)).ToHttpResult();
    }
}
