using Counterparties.Api.Endpoints.Suppliers.CreateSupplier;
using Counterparties.Api.Endpoints.Suppliers.DeleteSupplier;
using Counterparties.Api.Endpoints.Suppliers.GetSuppliers;
using Counterparties.Api.Endpoints.Suppliers.SyncKeepinCrmSuppliers;
using Counterparties.Api.Endpoints.Suppliers.UpdateSupplier;
using Counterparties.Api.Endpoints.Suppliers.UpdateSupplierBreviFields;

namespace Counterparties.Api.Endpoints.Suppliers;

/// <summary>«Контрагенти › Постачальники» (CP-001); KeepinCRM suppliers are synced, Brevi fields stay editable.</summary>
internal static class SuppliersEndpoints
{
    public static IEndpointRouteBuilder MapSuppliersEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("api/counterparties/suppliers").RequireAuthorization(CounterpartiesAccess.Counterparties)
            .WithTags("Suppliers");
        GetSuppliersEndpoint.Map(group).WithName("getCounterpartySuppliers");
        CreateSupplierEndpoint.Map(group).WithName("createCounterpartySupplier");
        UpdateSupplierEndpoint.Map(group).WithName("updateCounterpartySupplier");
        UpdateSupplierBreviFieldsEndpoint.Map(group).WithName("updateCounterpartySupplierBreviFields");
        SyncKeepinCrmSuppliersEndpoint.Map(group).WithName("syncCounterpartySuppliersFromKeepinCrm");
        DeleteSupplierEndpoint.Map(group).WithName("deleteCounterpartySupplier");
        return app;
    }
}
