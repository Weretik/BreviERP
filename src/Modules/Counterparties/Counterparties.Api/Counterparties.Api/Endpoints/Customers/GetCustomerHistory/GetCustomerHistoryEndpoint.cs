using BuildingBlocks.Api.Errors;
using Counterparties.Api.Access;
using Counterparties.Application.Features.Customers.Queries.GetCustomerHistory;
using Counterparties.Application.Features.Customers.Queries.GetCustomerHistory.Views;

namespace Counterparties.Api.Endpoints.Customers.GetCustomerHistory;

/// <summary>«Історія змін» of a client card (CP-002 R-07). A cheap signed-in read under the global soft limit.</summary>
internal static class GetCustomerHistoryEndpoint
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group.MapGet("{customerId:guid}/history", HandleAsync)
            .WithSummary("Get customer change history")
            .WithDescription("Admin or Manager (owned clients). Every change of the card, newest first: when, who (a staff account, or KeepinCRM for the sync), what (changed fields with before and after). Kept for the life of the client.")
            .Produces<CustomerHistoryPage>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound);

    private static async Task<IResult> HandleAsync(Guid customerId, ClaimsPrincipal user, [FromServices] ISender sender,
        int page = 1, int pageSize = GetCustomerHistoryQuery.DefaultPageSize, CancellationToken cancellationToken = default)
    {
        var actor = CustomerActorClaims.Read(user);
        return actor is null
            ? Results.Forbid()
            : (await sender.Send(new GetCustomerHistoryQuery(customerId, actor, page, pageSize), cancellationToken)).ToHttpResult();
    }
}
