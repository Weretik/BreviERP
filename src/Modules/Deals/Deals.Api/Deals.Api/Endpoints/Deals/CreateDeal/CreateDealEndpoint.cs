using Deals.Application.Features.Deals.Commands.CreateDeal;
using Deals.Application.Features.Deals.Queries.GetDeal;

namespace Deals.Api.Endpoints.Deals.CreateDeal;

/// <summary>«Нова угода» on «Угоди» or the client card (DEAL-002 R-01, R-02).</summary>
internal static class CreateDealEndpoint
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapPost("", HandleAsync).WithName("createDeal")
            .RequireAccessAction(AccessActionAttribute.Create)
            .WithSummary("Create a deal")
            .WithDescription("Page access:deals, action create. A deal of an active client of «Клієнти» " +
                             "(customerId required; 404 when there is no such active client). Lines are priced " +
                             "quantity × price; with lines the deal's total is their sum, without lines the typed " +
                             "total. No openedAt means now. `requestId` is new for every form: a repeat returns the " +
                             "first deal (200), the same id with other data answers 409. DEAL-003: responsibleUserId is an " +
                             "active Manager or Admin (404 otherwise), stageName one of «Етапи угод» (400 otherwise), " +
                             "retroBonus from 0 to the total (400 otherwise). DEAL-004: prepaidOn is the prepayment day, not " +
                             "after today; without openedAt it is also the opening day.")
            .Produces<DealDetailDto>(StatusCodes.Status201Created)
            .Produces<DealDetailDto>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

    private static async Task<IResult> HandleAsync(CreateDealRequest request, [FromServices] ISender sender,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(new CreateDealCommand(request.ToInput(), request.RequestId), cancellationToken);
        return result.Status == ResultStatus.Created
            ? Results.CreatedAtRoute("getDeal", new { id = result.Value.Id }, result.Value)
            : result.ToHttpResult();
    }
}
