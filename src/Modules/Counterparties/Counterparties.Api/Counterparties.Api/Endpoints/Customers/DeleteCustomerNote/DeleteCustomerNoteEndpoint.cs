using BuildingBlocks.Api.Errors;
using Counterparties.Api.Access;
using Counterparties.Application.Abstractions.Customers.Views;
using Counterparties.Application.Features.Customers.Commands.DeleteCustomerNote;

namespace Counterparties.Api.Endpoints.Customers.DeleteCustomerNote;

/// <summary>
/// «Видалити» a note of a client card (правка 19.12 п.3): the Delete action of «Контрагенти». A cheap signed-in write
/// under the global soft limit; the requestId journal makes a repeat return the first answer.
/// </summary>
internal static class DeleteCustomerNoteEndpoint
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group.MapDelete("{customerId:guid}/notes/{noteId:guid}", HandleAsync)
            .WithSummary("Delete customer note")
            .WithDescription("Action Delete of «Контрагенти»; Admin or Manager (owned clients). Hides the note from the card for good; «Історія змін» keeps its text and the KeepinCRM sync does not bring it back. requestId replays the same answer.")
            .RequireAccessAction(AccessActionAttribute.Delete)
            .Produces<CustomerDetail>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound);

    private static async Task<IResult> HandleAsync(Guid customerId, Guid noteId, [FromQuery] Guid requestId,
        ClaimsPrincipal user, [FromServices] ISender sender, CancellationToken cancellationToken)
    {
        var actor = CustomerActorClaims.Read(user);
        return actor is null
            ? Results.Forbid()
            : (await sender.Send(new DeleteCustomerNoteCommand(customerId, noteId, requestId, actor),
                cancellationToken)).ToHttpResult();
    }
}
