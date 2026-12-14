using Production.Api.Access;
using Production.Api.Endpoints.Work.CreateProductionWork;
using Production.Api.Endpoints.Work.GetProductionItemWork;
using Production.Api.Endpoints.Work.GetWorkChoices;
using Production.Api.Endpoints.Work.GetWorkLog;
using Production.Api.Endpoints.Work.ImportProductionWork;
using Production.Api.Endpoints.Work.RecalculateProductionWork;
using Production.Api.Endpoints.Work.VoidProductionWork;

namespace Production.Api.Endpoints.Work;

/// <summary>«Журнал робіт» and «Робота» of an item: Admin and the head of the workshop (PRD-D37).</summary>
internal static class ProductionWorkEndpoints
{
    public static IEndpointRouteBuilder MapProductionWorkEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("api/production").RequireAuthorization(ProductionAccess.WorkLog)
            .WithTags("ProductionWork");
        GetWorkLogEndpoint.Map(group);
        GetWorkChoicesEndpoint.Map(group);
        GetProductionItemWorkEndpoint.Map(group);
        CreateProductionWorkEndpoint.Map(group);
        VoidProductionWorkEndpoint.Map(group);
        RecalculateProductionWorkEndpoint.Map(group);
        ImportProductionWorkEndpoint.Map(group);
        return app;
    }
}
