using ManagerPayroll.Api.Endpoints.Rates.GetManagerPayrollRates;
using ManagerPayroll.Api.Endpoints.Rates.SetManagerPayrollRates;

namespace ManagerPayroll.Api.Endpoints.Rates;

/// <summary>The managers' rates (MPAY-001 R-04).</summary>
internal static class PayrollRatesEndpoints
{
    public static IEndpointRouteBuilder MapPayrollRateEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("api/manager-payroll").WithTags("ManagerPayroll")
            .RequireAuthorization(ManagerPayrollAccess.Page);
        GetManagerPayrollRatesEndpoint.Map(group);
        SetManagerPayrollRatesEndpoint.Map(group);
        return app;
    }
}
