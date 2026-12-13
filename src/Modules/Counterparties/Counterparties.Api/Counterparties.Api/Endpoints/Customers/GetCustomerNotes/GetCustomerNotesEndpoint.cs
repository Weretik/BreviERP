using BuildingBlocks.Api.Errors;
using Counterparties.Api.Access;
using Counterparties.Application.Features.Customers.Queries.GetCustomerNotes;

namespace Counterparties.Api.Endpoints.Customers.GetCustomerNotes;

/// <summary>«Нотатки» of a client card (CP-002 R-07). A cheap signed-in read under the global soft limit.</summary>
internal static class GetCustomerNotesEndpoint
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group.MapGet("{customerId:guid}/notes", HandleAsync)
            .WithSummary("Get customer notes")
            .WithDescription("Admin or Manager (owned clients). The client's notes, such as KeepinCRM comments and extra fields, newest first, at most 500.")
            .Produces<IReadOnlyList<CustomerNoteView>>()
            .ProducesProblem(StatusCodes.Status404NotFound);

    private static async Task<IResult> HandleAsync(Guid customerId, ClaimsPrincipal user, [FromServices] ISender sender,
        CancellationToken cancellationToken)
    {
        var actor = CustomerActorClaims.Read(user);
        return actor is null
            ? Results.Forbid()
            : (await sender.Send(new GetCustomerNotesQuery(customerId, actor), cancellationToken)).ToHttpResult();
    }
}
