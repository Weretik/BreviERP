using BuildingBlocks.Api.Errors;
using Counterparties.Api.Access;
using Counterparties.Application.Abstractions.Customers.Views;
using Counterparties.Application.Features.Customers.Commands.EditCustomerNote;

namespace Counterparties.Api.Endpoints.Customers.EditCustomerNote;

/// <summary>
/// «Редагувати» a note of a client card (правка 19.12 п.3). A cheap signed-in write under the global soft limit; the
/// requestId journal makes a repeat return the first answer.
/// </summary>
internal static class EditCustomerNoteEndpoint
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group.MapPut("{customerId:guid}/notes/{noteId:guid}", HandleAsync)
            .WithSummary("Edit customer note")
            .WithDescription("Admin or Manager (owned clients). Changes the text of a note; the date written and the author stay, «Історія змін» keeps the old and the new text, and the KeepinCRM sync no longer changes it. requestId replays the same payload.")
            .Produces<CustomerDetail>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound);

    private static async Task<IResult> HandleAsync(Guid customerId, Guid noteId, EditCustomerNoteRequest request,
        ClaimsPrincipal user, [FromServices] ISender sender, CancellationToken cancellationToken)
    {
        var actor = CustomerActorClaims.Read(user);
        return actor is null
            ? Results.Forbid()
            : (await sender.Send(new EditCustomerNoteCommand(customerId, noteId, request.Text, request.RequestId, actor),
                cancellationToken)).ToHttpResult();
    }
}
