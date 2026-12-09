using Microsoft.AspNetCore.RateLimiting;
using Counterparties.Application.Features.Suppliers.Commands.SyncKeepinCrmSuppliers;
using BuildingBlocks.Api.Errors;

namespace Counterparties.Api.Endpoints.Suppliers.SyncKeepinCrmSuppliers;

/// <summary>
/// Reads all suppliers from KeepinCRM and updates Brevi; the same run as the daily job. 409 while another KeepinCRM run
/// holds the shared lock; 503 when KeepinCRM is not set up or cannot be read.
/// </summary>
internal static class SyncKeepinCrmSuppliersEndpoint
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group.MapPost("keepin-sync", HandleAsync).RequireRateLimiting("HeavyOperation")
            .WithSummary("Refresh suppliers from KeepinCRM")
            .WithDescription("Reads GET /v1/suppliers from KeepinCRM page by page. A linked supplier is refreshed by keepinCrmId, an unlinked supplier with the same name (ignoring case, punctuation and ТОВ/ФОП) is linked, the rest are created. isActive and notes are never changed; nothing is deleted. Safe to repeat. The daily Cloud Run job runs the same use case. 409 while another KeepinCRM import or sync runs (one shared lock keeps every KeepinCRM reader under its 100 requests a minute); 503 when KeepinCRM cannot be read.")
            .Produces<KeepinCrmSupplierSyncResult>()
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable)
            .RequireAccessAction(AccessActionAttribute.Edit);

    private static async Task<IResult> HandleAsync([FromServices] ISender sender, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new SyncKeepinCrmSuppliersCommand(), cancellationToken);
        return result.ToHttpResult();
    }
}
