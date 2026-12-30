using BuildingBlocks.Api.Errors;
using Crm.Api.Access;
using Crm.Application.Features.Leads.Commands.ConvertLead;
using Crm.Application.Features.Leads.Shared;

namespace Crm.Api.Endpoints.Leads.ConvertCrmLead;

/// <summary>«Перетворити на клієнта» (LEAD-003).</summary>
internal static class ConvertCrmLeadEndpoint
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapPost("{id:long}/convert", HandleAsync).WithName("convertCrmLead")
            .WithSummary("Convert CRM lead to a client")
            .WithDescription("Requires access:leads (edit). Turns any lead into a client once: on the card `customerPublicId`, or on a new card when it is null. 409 when a card is surely this company and a new one was asked, when similar cards were found without `confirmNew`, when the lead is already a client, or when `version` is stale. A card that has a responsible keeps it; `responsibleUserId` is required when the lead has no manager. A repeat with the same `requestId` returns the same lead; other data under it is 409.")
            .RequireAccessAction(AccessActionAttribute.Edit)
            .Produces<LeadDetailResponse>();

    private static async Task<IResult> HandleAsync(long id, ConvertLeadInput input, ClaimsPrincipal user,
        [FromServices] ISender sender, CancellationToken cancellationToken)
    {
        var actor = LeadActorClaims.Read(user);
        if (actor is null) return Results.Forbid();
        return (await sender.Send(new ConvertLeadCommand(actor, id, input), cancellationToken)).ToHttpResult();
    }
}
