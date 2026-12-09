using Deals.Application.Features.Deals.Commands.ImportDealsFromKeepinCrm;
using Microsoft.AspNetCore.RateLimiting;

namespace Deals.Api.Endpoints.Deals.ImportDealsFromKeepinCrm;

/// <summary>«Оновити з KeepinCRM» on «Угоди»: temporary, removed with KeepinCRM (DEAL-001 D4).</summary>
internal static class ImportDealsFromKeepinCrmEndpoint
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapPost("keepincrm-import", HandleAsync).WithName("importDealsFromKeepinCrm")
            .RequireRateLimiting("HeavyOperation")
            .RequireAccessAction(AccessActionAttribute.Edit)
            .WithSummary("Import deals from KeepinCRM")
            .WithDescription("Page access:deals, action edit («Оновити з KeepinCRM»; Admin and the director by " +
                             "default). Reads every KeepinCRM agreement, archived ones too (GET /agreements, 25 a page, " +
                             "paced under KeepinCRM's 100 requests a minute), and adds or refreshes the deals by the " +
                             "agreement id in one save: a repeat adds nothing and leaves unchanged deals untouched. " +
                             "Clients are matched by their KeepinCRM id in «Клієнти»; deals without a match keep the " +
                             "client's name only. 409 while another KeepinCRM import or sync runs (one shared lock for every " +
                             "KeepinCRM reader); 503 when KeepinCRM cannot be read, " +
                             "and then nothing in Brevi changes.")
            .Produces<ImportDealsFromKeepinCrmResponse>()
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable);

    private static async Task<IResult> HandleAsync([FromServices] ISender sender, CancellationToken cancellationToken) =>
        (await sender.Send(new ImportDealsFromKeepinCrmCommand(), cancellationToken)).ToHttpResult();
}
