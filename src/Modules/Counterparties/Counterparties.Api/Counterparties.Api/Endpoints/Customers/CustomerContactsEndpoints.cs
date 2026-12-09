using Counterparties.Api.Endpoints.Customers.CreateCustomerContact;
using Counterparties.Api.Endpoints.Customers.ReviseCustomerContact;

namespace Counterparties.Api.Endpoints.Customers;

/// <summary>Contacts of a client (CP-001), and the old api/crm/customers/{id}/contacts path until release 2.</summary>
internal static class CustomerContactsEndpoints
{
    public static IEndpointRouteBuilder MapCustomerContactsEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("api/counterparties/customers/{customerId:guid}/contacts")
            .RequireAuthorization(CounterpartiesAccess.Counterparties)
            .WithTags("CustomerContacts");
        CreateCustomerContactEndpoint.Map(group).WithName("createCounterpartyCustomerContact");
        ReviseCustomerContactEndpoint.Map(group).WithName("reviseCounterpartyCustomerContact");

        var legacy = app.MapGroup("api/crm/customers/{customerId:guid}/contacts")
            .RequireAuthorization(CounterpartiesAccess.Counterparties)
            .ExcludeFromDescription();
        CreateCustomerContactEndpoint.Map(legacy);
        ReviseCustomerContactEndpoint.Map(legacy);
        return app;
    }
}
