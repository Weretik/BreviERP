using Deals.Api.Endpoints.Sales.GetMonthSales;

namespace Deals.Api.Endpoints.Sales;

/// <summary>Sales counted from the deals (DEAL-004), a part of the page «Угоди».</summary>
internal static class SalesEndpoints
{
    public static IEndpointRouteBuilder MapSalesEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("api/deals/sales").WithTags("Deals").RequireAuthorization(DealsAccess.Page);
        GetMonthSalesEndpoint.Map(group);
        return app;
    }
}
