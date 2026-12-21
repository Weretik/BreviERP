using Counterparties.Api.Endpoints.CustomerNames.DeleteCustomerAlias;
using Counterparties.Api.Endpoints.CustomerNames.DeleteLegalEntity;
using Counterparties.Api.Endpoints.CustomerNames.GetCustomerNames;
using Counterparties.Api.Endpoints.CustomerNames.SaveCustomerAlias;
using Counterparties.Api.Endpoints.CustomerNames.SaveLegalEntity;

namespace Counterparties.Api.Endpoints.CustomerNames;

/// <summary>«Юридичні особи та назви» of a client card (CP-004): api/counterparties/customers/{customerId}/names.</summary>
internal static class CustomerNamesEndpoints
{
    private const string Route = "api/counterparties/customers/{customerId:guid}/names";

    public static IEndpointRouteBuilder MapCustomerNamesEndpoints(this IEndpointRouteBuilder app)
    {
        var read = app.MapGroup(Route).RequireAuthorization(CounterpartiesAccess.CustomerNames).WithTags("CustomerNames");
        GetCustomerNamesEndpoint.Map(read).WithName("getCounterpartyCustomerNames");

        var write = app.MapGroup(Route).RequireAuthorization(CounterpartiesAccess.Counterparties).WithTags("CustomerNames");
        SaveLegalEntityEndpoint.MapCreate(write).WithName("createCounterpartyLegalEntity");
        SaveLegalEntityEndpoint.MapUpdate(write).WithName("updateCounterpartyLegalEntity");
        DeleteLegalEntityEndpoint.Map(write).WithName("deleteCounterpartyLegalEntity");
        SaveCustomerAliasEndpoint.MapCreate(write).WithName("createCounterpartyCustomerAlias");
        SaveCustomerAliasEndpoint.MapUpdate(write).WithName("updateCounterpartyCustomerAlias");
        DeleteCustomerAliasEndpoint.Map(write).WithName("deleteCounterpartyCustomerAlias");
        return app;
    }
}
