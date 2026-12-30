using Deals.Application.Features.Deals.Commands.EditDeal;
using Deals.Application.Features.Deals.Queries.GetDeal;

namespace Deals.Api.Endpoints.Deals.EditDeal;

/// <summary>«Редагувати» a deal made in Brevi or imported from KeepinCRM (DEAL-002 R-03).</summary>
internal static class EditDealEndpoint
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapPut("{id:guid}", HandleAsync).WithName("editDeal")
            .RequireAccessAction(AccessActionAttribute.Edit)
            .WithSummary("Edit a deal")
            .WithDescription("Page access:deals, action edit. Replaces every field and the lines; sums as on create. " +
                             "A stale version answers 409 «Угоду вже змінив хтось інший…»; nothing different writes " +
                             "nothing. A newly chosen client must be active (404 otherwise); a deal linked to a client " +
                             "cannot lose it; an imported deal whose client was never found may stay unlinked. The " +
                             "first change of an imported deal stops «Оновити з KeepinCRM» from overwriting it. DEAL-003: " +
                             "a newly chosen responsibleUserId must be an active Manager or Admin (the same one stays " +
                             "even if blocked; none keeps an imported name never linked); a new stageName must be one " +
                             "of «Етапи угод», the deal's own stage may stay; retroBonus from 0 to the total. DEAL-004: " +
                             "prepaidOn (null clears it) is not after today; marked for the first time without " +
                             "openedAt, it also becomes the opening day.")
            .Produces<DealDetailDto>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

    private static async Task<IResult> HandleAsync(Guid id, EditDealRequest request, [FromServices] ISender sender,
        CancellationToken cancellationToken) =>
        (await sender.Send(new EditDealCommand(id, request.Version, request.ToInput()), cancellationToken))
        .ToHttpResult();
}
