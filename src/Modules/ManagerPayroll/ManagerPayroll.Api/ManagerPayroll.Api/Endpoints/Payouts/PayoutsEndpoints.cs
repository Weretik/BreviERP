using ManagerPayroll.Api.Endpoints.Payouts.CancelManagerPayout;
using ManagerPayroll.Api.Endpoints.Payouts.CreateManagerPayout;
using ManagerPayroll.Api.Endpoints.Payouts.GetManagerPayoutOptions;

namespace ManagerPayroll.Api.Endpoints.Payouts;

/// <summary>Paid salaries (MPAY-001 R-06–R-10).</summary>
internal static class PayoutsEndpoints
{
    public static IEndpointRouteBuilder MapPayoutEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("api/manager-payroll").WithTags("ManagerPayroll")
            .RequireAuthorization(ManagerPayrollAccess.Page);
        CancelManagerPayoutEndpoint.Map(group);
        CreateManagerPayoutEndpoint.Map(group);
        GetManagerPayoutOptionsEndpoint.Map(group);
        return app;
    }
}
