using Counterparties.Api.Endpoints.Customers.CreateCustomer;
using Counterparties.Api.Endpoints.Customers.GetCustomer;
using Counterparties.Api.Endpoints.Customers.GetCustomerHistory;
using Counterparties.Api.Endpoints.Customers.GetCustomerNotes;
using Counterparties.Api.Endpoints.Customers.GetCustomers;
using Counterparties.Api.Endpoints.Customers.MergeCustomers;
using Counterparties.Api.Endpoints.Customers.ReviseCustomer;
using Counterparties.Api.Endpoints.Customers.SyncCustomersFromKeepinCrm;

namespace Counterparties.Api.Endpoints.Customers;

/// <summary>«Контрагенти › Клієнти» (CP-001): api/counterparties/customers, and the old api/crm/customers path.</summary>
internal static class CustomersEndpoints
{
    public static IEndpointRouteBuilder MapCustomersEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("api/counterparties/customers").RequireAuthorization(CounterpartiesAccess.Counterparties)
            .WithTags("Customers");
        GetCustomersEndpoint.Map(group).WithName("getCounterpartyCustomers");
        GetCustomerEndpoint.Map(group).WithName("getCounterpartyCustomer");
        GetCustomerHistoryEndpoint.Map(group).WithName("getCounterpartyCustomerHistory");
        GetCustomerNotesEndpoint.Map(group).WithName("getCounterpartyCustomerNotes");
        CreateCustomerEndpoint.Map(group).WithName("createCounterpartyCustomer");
        ReviseCustomerEndpoint.Map(group).WithName("reviseCounterpartyCustomer");
        MergeCustomersEndpoint.Map(group).WithName("mergeCounterpartyCustomers");
        SyncCustomersFromKeepinCrmEndpoint.Map(group).WithName("syncCounterpartyCustomersFromKeepinCrm");

        // CP-001 R-07: the admin deployed before brevi-web moves keeps calling api/crm/customers; remove in release 2.
        var legacy = app.MapGroup("api/crm/customers").RequireAuthorization(CounterpartiesAccess.Counterparties)
            .ExcludeFromDescription();
        GetCustomersEndpoint.Map(legacy);
        GetCustomerEndpoint.Map(legacy);
        CreateCustomerEndpoint.Map(legacy);
        ReviseCustomerEndpoint.Map(legacy);
        MergeCustomersEndpoint.Map(legacy);
        SyncCustomersFromKeepinCrmEndpoint.Map(legacy);
        return app;
    }
}
