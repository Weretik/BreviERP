using Crm.Api.Access;
using Crm.Application.Features.Leads.Commands.CreateLead;
using Crm.Application.Features.Leads.Shared;
using BuildingBlocks.Api.Errors;

namespace Crm.Api.Endpoints.Leads.CreateCrmLead;

/// <summary>«Додати лід» (LEAD-001 R-15).</summary>
internal static class CreateCrmLeadEndpoint
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapPost("", HandleAsync).WithName("createCrmLead")
            .WithSummary("Create CRM lead")
            .WithDescription("Requires access:leads (edit). «Додати лід»: a lead with source `Manual`; company and phone are required, `takeForMe` takes it at once. A company that already has a lead (case, quotes and spaces ignored) answers 409 naming it. `requestId` is new for every form: a repeat returns the first lead (200), the same id with other data answers 409.")
            .RequireAccessAction(AccessActionAttribute.Edit)
            .Produces<LeadDetailResponse>(StatusCodes.Status201Created)
            .Produces<LeadDetailResponse>();

    private static async Task<IResult> HandleAsync(CreateLeadInput input, ClaimsPrincipal user,
        [FromServices] ISender sender, CancellationToken cancellationToken)
    {
        var actor = LeadActorClaims.Read(user);
        if (actor is null) return Results.Forbid();
        var result = await sender.Send(new CreateLeadCommand(actor, input), cancellationToken);
        return result.Status == ResultStatus.Created
            ? Results.CreatedAtRoute("getCrmLead", new { id = result.Value.Id }, result.Value)
            : result.ToHttpResult();
    }
}
