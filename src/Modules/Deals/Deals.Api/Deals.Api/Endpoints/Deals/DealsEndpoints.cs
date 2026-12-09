using Deals.Api.Endpoints.Deals.GetDeal;
using Deals.Api.Endpoints.Deals.GetDeals;
using Deals.Api.Endpoints.Deals.ImportDealsFromKeepinCrm;

namespace Deals.Api.Endpoints.Deals;

/// <summary>«Угоди»: read-only list and card, and the temporary import from KeepinCRM.</summary>
internal static class DealsEndpoints
{
    public static IEndpointRouteBuilder MapDealEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("api/deals").WithTags("Deals").RequireAuthorization(DealsAccess.Page);
        GetDealsEndpoint.Map(group);
        GetDealEndpoint.Map(group);
        ImportDealsFromKeepinCrmEndpoint.Map(group);
        return app;
    }
}
