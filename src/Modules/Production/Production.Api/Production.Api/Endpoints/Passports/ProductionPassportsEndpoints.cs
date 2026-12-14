using Production.Api.Access;
using Production.Api.Endpoints.Passports.GetProductionItemPassport;
using Production.Api.Endpoints.Passports.GetProductionOrderPassports;

namespace Production.Api.Endpoints.Passports;

/// <summary>
/// Model passports for «Друк завдання + паспорт моделі» (PRD-D73): everyone who opens the task may print it, so the
/// passports need only the «Виробничі завдання» page, not «Медіатека» or «Товари».
/// </summary>
internal static class ProductionPassportsEndpoints
{
    public static IEndpointRouteBuilder MapProductionPassportsEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("api/production/orders").RequireAuthorization(ProductionAccess.Orders)
            .WithTags("ProductionPassports");
        GetProductionOrderPassportsEndpoint.Map(group);
        GetProductionItemPassportEndpoint.Map(group);
        return app;
    }
}
