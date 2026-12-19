using Shipping.Application.Features.Tracking.Queries.GetShippingStatus;

namespace Shipping.Api.Endpoints.Settings.GetShippingStatus;

internal static class GetShippingStatusEndpoint
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapGet("status", HandleAsync).WithName("getShippingStatus")
            .WithSummary("Whether Nova Poshta is connected and the last status run")
            .WithDescription("«Адміністрування → Нова пошта» (SHP-001 R-09), page access:nova-poshta-settings. Says " +
                             "whether the API key is set (never the key), when «Статуси Нової пошти» last ran, how many " +
                             "waybills it checked and changed, its error, and how many shipments are tracked.")
            .Produces<ShippingStatusDto>();

    private static async Task<IResult> HandleAsync([FromServices] ISender sender, CancellationToken cancellationToken) =>
        (await sender.Send(new GetShippingStatusQuery(), cancellationToken)).ToHttpResult();
}
