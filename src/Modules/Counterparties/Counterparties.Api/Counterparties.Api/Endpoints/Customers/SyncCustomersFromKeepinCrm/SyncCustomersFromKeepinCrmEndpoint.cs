using Microsoft.AspNetCore.RateLimiting;
using Counterparties.Application.Features.Customers.Commands.SyncKeepinCrmClients.Results;
using Counterparties.Api.Access;
using Counterparties.Application.Features.Customers.Commands.SyncKeepinCrmClients;
using BuildingBlocks.Api.Errors;

namespace Counterparties.Api.Endpoints.Customers.SyncCustomersFromKeepinCrm;

/// <summary>«Оновити з KeepinCRM»: the same run as the daily job; removeUnlinked deletes, so it is admin-only.</summary>
internal static class SyncCustomersFromKeepinCrmEndpoint
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group.MapPost("keepin-sync", HandleAsync).RequireRateLimiting("HeavyOperation")
            .WithSummary("Sync customers from KeepinCRM")
            .WithDescription("Admin or Manager. Reads every KeepinCRM client (GET /clients, q[lead_false]=true) and brings Brevi clients in line, matched only by the external identity keepincrm/client/id. dryRun (default true) saves nothing. removeUnlinked is Admin-only and is for the one-time transfer - Brevi clients without a KeepinCRM link are deleted, those used by quotes or custom sewing are hidden. The daily brevierp-sync step keepin-clients runs the same use case with dryRun false and removeUnlinked false. 409 while another KeepinCRM import or sync runs (one shared lock keeps every KeepinCRM reader under its 100 requests a minute); 503 when KeepinCRM cannot be read.")
            .RequireAccessAction(AccessActionAttribute.Edit)
            .Produces<KeepinCrmClientSyncResult>()
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable);

    private static async Task<IResult> HandleAsync(SyncKeepinCrmClientsRequest? request, ClaimsPrincipal user,
        [FromServices] ISender sender, CancellationToken cancellationToken)
    {
        var actor = CustomerActorClaims.Read(user);
        if (actor is null) return Results.Forbid();
        request ??= new SyncKeepinCrmClientsRequest();
        if (request.RemoveUnlinked && !actor.IsAdmin) return Results.Forbid();
        var result = await sender.Send(new SyncKeepinCrmClientsCommand(request.DryRun, request.RemoveUnlinked),
            cancellationToken);
        return result.ToHttpResult();
    }
}
