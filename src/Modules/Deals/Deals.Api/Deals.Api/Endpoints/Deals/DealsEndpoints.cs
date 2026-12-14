using Deals.Api.Endpoints.Deals.CreateDeal;
using Deals.Api.Endpoints.Deals.DeleteDeal;
using Deals.Api.Endpoints.Deals.EditDeal;
using Deals.Api.Endpoints.Deals.GetDeal;
using Deals.Api.Endpoints.Deals.GetDealLinks;
using Deals.Api.Endpoints.Deals.GetDealOptions;
using Deals.Api.Endpoints.Deals.GetDeals;
using Deals.Api.Endpoints.Deals.ImportDealsFromKeepinCrm;
using Deals.Api.Endpoints.Deals.SaveDealStages;

namespace Deals.Api.Endpoints.Deals;

/// <summary>«Угоди»: list, card, options, create, edit and delete, «Етапи угод», and the temporary KeepinCRM import.</summary>
internal static class DealsEndpoints
{
    public static IEndpointRouteBuilder MapDealEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("api/deals").WithTags("Deals").RequireAuthorization(DealsAccess.Page);
        GetDealsEndpoint.Map(group);
        GetDealOptionsEndpoint.Map(group);
        GetDealEndpoint.Map(group);
        GetDealLinksEndpoint.Map(group);
        CreateDealEndpoint.Map(group);
        EditDealEndpoint.Map(group);
        DeleteDealEndpoint.Map(group);
        SaveDealStagesEndpoint.Map(group);
        ImportDealsFromKeepinCrmEndpoint.Map(group);
        return app;
    }
}
