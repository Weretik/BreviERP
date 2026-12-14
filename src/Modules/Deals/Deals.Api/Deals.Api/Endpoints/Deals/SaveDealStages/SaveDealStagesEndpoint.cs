using Deals.Application.Features.Stages.Commands.SaveDealStages;

namespace Deals.Api.Endpoints.Deals.SaveDealStages;

/// <summary>«Етапи угод» on «Угоди» (DEAL-003 D2, R-06).</summary>
internal static class SaveDealStagesEndpoint
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapPut("stages", HandleAsync).WithName("saveDealStages")
            .RequireAccessAction(AccessActionAttribute.Edit)
            .WithSummary("Save the list of deal stages")
            .WithDescription("Page access:deals, action edit. Replaces «Етапи угод» with the names in order: trimmed, " +
                             "empty ones dropped, a name twice (case ignored) answers 400, at most 100 of up to 300 " +
                             "characters. Deals keep the stage they have. Answers the saved list; a save racing another " +
                             "answers 409.")
            .Produces<DealStagesDto>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status409Conflict);

    private static async Task<IResult> HandleAsync(SaveDealStagesRequest request, [FromServices] ISender sender,
        CancellationToken cancellationToken) =>
        (await sender.Send(new SaveDealStagesCommand(request.Names), cancellationToken)).ToHttpResult();
}

/// <summary>Body of «Етапи угод»: every stage, in order.</summary>
public sealed record SaveDealStagesRequest(IReadOnlyList<string> Names);
