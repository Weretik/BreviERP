using ManagerPayroll.Api.Endpoints.Months.GetManagerPayrollMonth;
using ManagerPayroll.Api.Endpoints.Months.SetManagerPayrollDays;

namespace ManagerPayroll.Api.Endpoints.Months;

/// <summary>The month of «Зарплата менеджерів» and its days (MPAY-001 R-02, R-03).</summary>
internal static class PayrollMonthsEndpoints
{
    public static IEndpointRouteBuilder MapPayrollMonthEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("api/manager-payroll").WithTags("ManagerPayroll")
            .RequireAuthorization(ManagerPayrollAccess.Page);
        GetManagerPayrollMonthEndpoint.Map(group);
        SetManagerPayrollDaysEndpoint.Map(group);
        return app;
    }
}
