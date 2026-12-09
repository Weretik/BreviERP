using Crm.Api.Access;
using Crm.Application.Features.Leads.Commands.AssignLeadOwner;
using Crm.Application.Features.Leads.Shared;
using BuildingBlocks.Api.Errors;

namespace Crm.Api.Endpoints.Leads.AssignCrmLeadOwner;

/// <summary>«Менеджер» of a lead (LEAD-001 R-14).</summary>
internal static class AssignCrmLeadOwnerEndpoint
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapPut("{id:long}/owner", HandleAsync).WithName("assignCrmLeadOwner")
            .WithSummary("Assign CRM lead owner")
            .WithDescription("Requires access:leads (edit). Sets the manager of a lead; `ownerUserId` null frees it. A Manager takes only a free lead for himself (403 otherwise, 409 with the owner's name when taken) and frees only his own; Admin and the director give any open lead to any active Manager or free it. A change of owner deletes the open «Подзвонити» task. `version` as loaded; 409 when stale.")
            .Produces<LeadDetailResponse>();

    private static async Task<IResult> HandleAsync(long id, AssignLeadOwnerInput input, ClaimsPrincipal user,
        [FromServices] ISender sender, CancellationToken cancellationToken)
    {
        var actor = LeadActorClaims.Read(user);
        if (actor is null) return Results.Forbid();
        return (await sender.Send(new AssignLeadOwnerCommand(actor, id, input), cancellationToken)).ToHttpResult();
    }
}
