using Counterparties.Api.Endpoints.Suppliers.CreateSupplier;
using Counterparties.Api.Endpoints.Suppliers.DeleteSupplier;
using Counterparties.Api.Endpoints.Suppliers.GetSuppliers;
using Counterparties.Api.Endpoints.Suppliers.SyncKeepinCrmSuppliers;
using Counterparties.Api.Endpoints.Suppliers.UpdateSupplier;
using Counterparties.Api.Endpoints.Suppliers.UpdateSupplierBreviFields;

namespace Counterparties.Api.Endpoints.Suppliers;

/// <summary>
/// «Контрагенти › Постачальники» (CP-001); KeepinCRM suppliers are synced, Brevi fields stay editable. The old
/// api/reference/suppliers path stays until release 2.
/// </summary>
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

        // CP-001 R-07: the admin deployed before brevi-web moves keeps calling api/reference/suppliers; remove in release 2.
        var legacy = app.MapGroup("api/reference/suppliers").RequireAuthorization(CounterpartiesAccess.Counterparties)
            .ExcludeFromDescription();
        GetSuppliersEndpoint.Map(legacy);
        CreateSupplierEndpoint.Map(legacy);
        UpdateSupplierEndpoint.Map(legacy);
        UpdateSupplierBreviFieldsEndpoint.Map(legacy);
        SyncKeepinCrmSuppliersEndpoint.Map(legacy);
        DeleteSupplierEndpoint.Map(legacy);
        return app;
    }
}
