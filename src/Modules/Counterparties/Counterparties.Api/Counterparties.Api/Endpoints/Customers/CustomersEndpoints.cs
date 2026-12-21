using Counterparties.Api.Endpoints.Customers.AddCustomerNote;
using Counterparties.Api.Endpoints.Customers.CreateCustomer;
using Counterparties.Api.Endpoints.Customers.DeleteCustomerNote;
using Counterparties.Api.Endpoints.Customers.EditCustomerNote;
using Counterparties.Api.Endpoints.Customers.GetCustomer;
using Counterparties.Api.Endpoints.Customers.GetCustomerHistory;
using Counterparties.Api.Endpoints.Customers.GetCustomerNotes;
using Counterparties.Api.Endpoints.Customers.GetCustomerResponsibles;
using Counterparties.Api.Endpoints.Customers.GetCustomers;
using Counterparties.Api.Endpoints.Customers.MergeCustomers;
using Counterparties.Api.Endpoints.Customers.ReviseCustomer;
using Counterparties.Api.Endpoints.Customers.SyncCustomersFromKeepinCrm;

namespace Counterparties.Api.Endpoints.Customers;

/// <summary>«Контрагенти › Клієнти» (CP-001): api/counterparties/customers.</summary>
internal static class CustomersEndpoints
{
    public static IEndpointRouteBuilder MapCustomersEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("api/counterparties/customers").RequireAuthorization(CounterpartiesAccess.Counterparties)
            .WithTags("Customers");
        GetCustomersEndpoint.Map(group).WithName("getCounterpartyCustomers");
        GetCustomerResponsiblesEndpoint.Map(group).WithName("getCounterpartyCustomerResponsibles");
        GetCustomerEndpoint.Map(group).WithName("getCounterpartyCustomer");
        GetCustomerHistoryEndpoint.Map(group).WithName("getCounterpartyCustomerHistory");
        GetCustomerNotesEndpoint.Map(group).WithName("getCounterpartyCustomerNotes");
        AddCustomerNoteEndpoint.Map(group).WithName("addCounterpartyCustomerNote");
        EditCustomerNoteEndpoint.Map(group).WithName("editCounterpartyCustomerNote");
        DeleteCustomerNoteEndpoint.Map(group).WithName("deleteCounterpartyCustomerNote");
        CreateCustomerEndpoint.Map(group).WithName("createCounterpartyCustomer");
        ReviseCustomerEndpoint.Map(group).WithName("reviseCounterpartyCustomer");
        MergeCustomersEndpoint.Map(group).WithName("mergeCounterpartyCustomers");
        SyncCustomersFromKeepinCrmEndpoint.Map(group).WithName("syncCounterpartyCustomersFromKeepinCrm");
        return app;
    }
}
