using BuildingBlocks.Api.Errors;
using Counterparties.Api.Access;
using Counterparties.Application.Abstractions.Customers.Views;
using Counterparties.Application.Features.Customers.Commands.AddCustomerNote;

namespace Counterparties.Api.Endpoints.Customers.AddCustomerNote;

/// <summary>
/// «Додати нотатку» on a client card (19.12.2026). A cheap signed-in write under the global soft limit; the requestId
/// journal makes a repeat return the first answer.
/// </summary>
internal static class AddCustomerNoteEndpoint
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group.MapPost("{customerId:guid}/notes", HandleAsync)
            .WithSummary("Add customer note")
            .WithDescription("Action Edit of «Контрагенти» («Змінювати картки, контакти, нотатки й файли»), own clients unless Admin. Adds a note with the current date and the author's name; requestId replays the same payload.")
            .RequireAccessAction(AccessActionAttribute.Edit)
            .Produces<CustomerDetail>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound);

    private static async Task<IResult> HandleAsync(Guid customerId, AddCustomerNoteRequest request,
        ClaimsPrincipal user, [FromServices] ISender sender, CancellationToken cancellationToken)
    {
        var actor = CustomerActorClaims.Read(user);
        return actor is null
            ? Results.Forbid()
            : (await sender.Send(new AddCustomerNoteCommand(customerId, request.Text, request.RequestId, actor),
                cancellationToken)).ToHttpResult();
    }
}
