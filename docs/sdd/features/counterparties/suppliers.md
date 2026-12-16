# Suppliers

**Static code review:** 2026-12-09. **Module:** counterparties (moved from Reference by [CP-001](../../specs/counterparties/001-counterparties-module/README.md)).

CRUD operations and list retrieval for the «Постачальники» lookup. Suppliers come from KeepinCRM: the daily `brevierp-sync` job and «Оновити з KeepinCRM» refresh them ([runbook](../../operations/jobs/sync-job.md)). A linked supplier's card (name, «Що закуповуємо», contacts, site, tags) is read-only in Brevi; activity («Використовувати в проєкті») and notes are always edited in Brevi. Manual suppliers can still be added. A supplier that a fabric or a garment accessory names cannot be deleted (409, CP-001 R-04); switch it off instead. Specification: [REF-001](../../specs/reference/001-suppliers-keepincrm/README.md), module move [CP-001](../../specs/counterparties/001-counterparties-module/README.md).

Routes: `/api/counterparties/suppliers` (create, list, update, Brevi fields, delete, `keepin-sync`). The old `/api/reference/suppliers...` aliases were removed in CP-001 release 2 (2026-12-16).

## Structure and Relationships

[SuppliersEndpoints](../../../../src/Modules/Counterparties/Counterparties.Api/Counterparties.Api/Endpoints/Suppliers/SuppliersEndpoints.cs) maps the routes. Handlers in `Features/Suppliers` validate the data; [Supplier](../../../../src/Modules/Counterparties/Counterparties.Domain/Counterparties.Domain/Suppliers/Supplier.cs) is the domain entity, stored by `SupplierRepository` in [CounterpartiesDbContext](../../../../src/Modules/Counterparties/Counterparties.Infrastructure/Counterparties.Infrastructure/Persistence/CounterpartiesDbContext.cs) (schema `counterparties`). Other modules use suppliers only through `Counterparties.Contracts/Suppliers`: `ISupplierDirectory` (list and find by name), `ISupplierRegistry` (resolve and create names for the Reference sheet imports) and `ISupplierUsageSource` (Reference, Catalog, Warehouse and Purchasing implement it; delete answers 409 when any of them uses the supplier). The repository only marks changes; each handler saves once.

## Code Structure

Verified entry points and key feature components are shown; the tree does not list every supporting file.

```text
src/Modules/Counterparties/
├── Counterparties.Api/Counterparties.Api/Endpoints/Suppliers/
│   └── {CreateSupplier,DeleteSupplier,GetSuppliers,SyncKeepinCrmSuppliers,UpdateSupplier,UpdateSupplierBreviFields}/  # one folder per use case
├── Counterparties.Application/Counterparties.Application/
│   ├── Abstractions/Suppliers/            # ISupplierRepository, KeepinCrm/ supplier source port
│   └── Features/Suppliers/
│       ├── Commands/{CreateSupplier,UpdateSupplier,UpdateSupplierBreviFields,DeleteSupplier}/
│       ├── Commands/ResolveSupplierNames/  # ISupplierRegistry for sheet imports
│       ├── Commands/SyncKeepinCrmSuppliers/KeepinCrmSupplierSync.cs  # KeepinCRM → Brevi refresh
│       ├── Queries/{GetSuppliers,GetSupplierByName}/
│       └── Shared/                     # SupplierByIdSpec, SupplierNameKey (sync and sheet imports)
├── Counterparties.Contracts/Counterparties.Contracts/Suppliers/  # ISupplierDirectory, ISupplierRegistry, ISupplierUsageSource, SupplierInfo
├── Counterparties.Domain/Counterparties.Domain/Suppliers/Supplier.cs
└── Counterparties.Infrastructure/Counterparties.Infrastructure/
    ├── Integrations/KeepinCrm/Suppliers/  # KeepinCRM source on the shared KeepinCrmPageClient and parser; the sync holds the shared KeepinCRM read lock
    ├── Persistence/Repositories/SupplierRepository.cs
    └── Persistence/Seeding/Suppliers/     # supplier.json seed
src/Modules/Reference/Reference.Infrastructure/Reference.Infrastructure/Persistence/Repositories/MaterialSupplierUsage.cs  # fabrics/accessories usage check
src/Modules/Catalog/Catalog.Infrastructure/Catalog.Infrastructure/Adapters/Reference/CatalogSupplierUsage.cs  # PPE products, offers, price sources
src/Modules/Warehouse/Warehouse.Infrastructure/Warehouse.Infrastructure/Adapters/Reference/WarehouseSupplierUsage.cs  # fabric movements
src/Modules/Purchasing/Purchasing.Infrastructure/Purchasing.Infrastructure/Adapters/Counterparties/PurchaseSupplierUsage.cs  # purchase messages
```

## Structure Diagram

```mermaid
flowchart LR
    A["SuppliersEndpoints"] --> B["Supplier handlers"]
    B --> C["Supplier"]
    B --> D["ISupplierRepository"]
    D -.-> E["SupplierRepository"]
    E --> F["CounterpartiesDbContext (counterparties schema)"]
    B -->|delete| U["ISupplierUsageSource"]
    U -.-> R["Reference, Catalog, Warehouse, Purchasing usage sources"]
    G["Reference fabrics and accessories"] -->|ISupplierDirectory / ISupplierRegistry| B
    H["Purchasing, Warehouse, Production, Catalog, Accounting"] -->|ISupplierDirectory| B
```

## Tests

`tests/UnitTests/Counterparties/Suppliers/` (`SupplierTests`, `KeepinCrmSupplierParserTests`, `KeepinCrmSupplierSyncTests`, `SupplierActivityTests`, `DeleteSupplierTests`): `dotnet test tests/UnitTests/UnitTests.csproj --filter FullyQualifiedName~UnitTests.Counterparties`. The data copy from `reference."Suppliers"` (release 1) and the drop of the old table (release 2): `tests/IntegrationTests/Counterparties/CounterpartiesDataCopyTests.cs`. Route access: `tests/HostApiTests` `ApiAccessTests`.

**Data:** [counterparties schema](../../architecture/data-model/counterparties.md)

## Related Sources

[OpenAPI](../../contracts/openapi.json) · [Counterparties boundaries](../../architecture/overview/modules.md#counterparties).
