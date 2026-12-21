using Counterparties.Application.Abstractions.Customers.Views;
using Counterparties.Application.Features.Customers.Commands.RemoveCustomerAlias;

namespace Counterparties.Api.Endpoints.CustomerNames.DeleteCustomerAlias;

/// <summary>A cheap signed-in write under the global soft limit; the requestId journal makes a repeat return the first answer.</summary>
internal static class DeleteCustomerAliasEndpoint
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group.MapDelete("aliases/{aliasId:guid}", HandleAsync)
            .WithSummary("Delete customer alternative name")
            .WithDescription("Action Edit of «Контрагенти»; Admin or Manager (owned clients). requestId replays the same answer.")
            .RequireAccessAction(AccessActionAttribute.Edit)
            .Produces<CustomerDetail>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

    private static async Task<IResult> HandleAsync(Guid customerId, Guid aliasId, [FromQuery] Guid requestId,
        [FromQuery] long expectedRevision, ClaimsPrincipal user, [FromServices] ISender sender,
        CancellationToken cancellationToken)
    {
        var actor = CustomerActorClaims.Read(user);
        return actor is null
            ? Results.Forbid()
            : (await sender.Send(new RemoveCustomerAliasCommand(customerId, aliasId, expectedRevision, requestId, actor),
                cancellationToken)).ToHttpResult();
    }
}
