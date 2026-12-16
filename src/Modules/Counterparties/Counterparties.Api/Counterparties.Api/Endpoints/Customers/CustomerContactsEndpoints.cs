using Counterparties.Api.Endpoints.Customers.CreateCustomerContact;
using Counterparties.Api.Endpoints.Customers.ReviseCustomerContact;

namespace Counterparties.Api.Endpoints.Customers;

/// <summary>Contacts of a client (CP-001).</summary>
internal static class CustomerContactsEndpoints
{
    public static IEndpointRouteBuilder MapCustomerContactsEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("api/counterparties/customers/{customerId:guid}/contacts")
            .RequireAuthorization(CounterpartiesAccess.Counterparties)
            .WithTags("CustomerContacts");
        CreateCustomerContactEndpoint.Map(group).WithName("createCounterpartyCustomerContact");
        ReviseCustomerContactEndpoint.Map(group).WithName("reviseCounterpartyCustomerContact");
        return app;
    }
}
