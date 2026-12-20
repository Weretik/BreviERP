using Accounting.Api.Endpoints.Receivables.GetCustomerSettlement;
using Accounting.Api.Endpoints.Receivables.GetReceivablesPolicy;
using Accounting.Api.Endpoints.Receivables.SetCustomerOpeningBalance;
using Accounting.Api.Endpoints.Receivables.SetReceivablesStartDate;

namespace Accounting.Api.Endpoints.Receivables;

/// <summary>Client debts from the start date (REC-001). 409 on a stale version: someone saved first.</summary>
internal static class ReceivablesEndpoints
{
    public static IEndpointRouteBuilder MapReceivablesEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("api/accounting/receivables").WithTags("Receivables");
        GetReceivablesPolicyEndpoint.Map(group);
        SetReceivablesStartDateEndpoint.Map(group);
        GetCustomerSettlementEndpoint.Map(group);
        SetCustomerOpeningBalanceEndpoint.Map(group);
        return app;
    }
}
