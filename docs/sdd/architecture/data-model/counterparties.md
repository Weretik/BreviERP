# `counterparties` — Counterparties Module Data

**Source:** [Counterparties snapshot](../../../../src/Modules/Counterparties/Counterparties.Infrastructure/Counterparties.Infrastructure/Persistence/Migrations/CounterpartiesDbContextModelSnapshot.cs) and [configurations](../../../../src/Modules/Counterparties/Counterparties.Infrastructure/Counterparties.Infrastructure/Persistence/Configurations/), verified 2026-12-09. [Back to database map](README.md).

`Counterparties.Infrastructure.Persistence.CounterpartiesDbContext` owns schema `counterparties`: clients («Клієнти») and suppliers («Постачальники») of «Контрагенти» ([CP-001](../../specs/counterparties/001-counterparties-module/README.md), [ADR-0023](../decisions/0023-counterparties-module.md)). Migration history is `counterparties.__EFMigrationsHistory`. The first migration `InitialCounterparties` creates the tables and copies the rows from `crm` and `reference` with the same ids (idempotent `INSERT ... SELECT ... ON CONFLICT DO NOTHING`, guarded by `to_regclass`, sequences moved past the copied ids with `setval`).

| Table | PK | Main data and purpose |
| --- | --- | --- |
| `Customers` | generated long `Id` | Unique Guid `PublicId`, kind/names/tax identity, typed int Identity owner reference, active, optimistic revision, UTC audit; restrictive self-FK `MergedIntoId` keeps the merge survivor; nullable `KeepinSyncedAt`; generated `SearchText` with a trigram index. |
| `CustomerContacts` | generated long `Id` | `PublicId`, restrictive Customer FK, name/position/active/primary; partial unique index allows one active primary contact per customer. |
| `ContactChannels` | generated long `Id` | Contact FK, email/phone raw and normalized values; unique within contact/kind/normalized value. |
| `CustomerExternalIdentities` | generated long `Id` | Restrictive Customer FK; unique source/type/externalId across customers (KeepinCRM id lives here). |
| `MutationRequests` | technical long `Id` | Unique actor/operation/requestId, input hash, customer `PublicId`, intent/result audit JSON, UTC time; written in the same transaction as the business change (idempotency). |
| `Suppliers` | `Id` (int) | Suppliers and contacts; optional unique `KeepinCrmId`, Brevi-owned `PurchaseCategories`, `IsActive`, `Notes`. |
| `OutboxMessages` | `Id` | Module outbox: customer and supplier domain events for «Журнал дій». |

No physical FK leaves the schema. Other modules keep `CustomerId` and `SupplierId` as shared-kernel values ([ADR-0020](../decisions/0020-shared-kernel-ids-across-modules.md)): Crm (`Quotes.CustomerId`, tasks, embroidery by `PublicId`), Production, Accounting (`Transactions` counterparty id), Reference (`FabricsReference.ProviderId`, `GarmentAccessoriesReference.SupplierId`, indexed, no FK since `MoveSuppliersToCounterparties`), Purchasing, Warehouse and Catalog (PPE supplier). Delete of a supplier is refused (409) while Reference reports it in use through `ISupplierUsageSource`.

Release 1 keeps the old tables `crm."Customers"`, `crm."CustomerContacts"`, `crm."ContactChannels"`, `crm."CustomerExternalIdentities"`, `crm."MutationRequests"` and `reference."Suppliers"` unchanged and unused; release 2 of CP-001 drops them. Row-count check and rollback SQL: [CP-001 rollback runbook](../../specs/counterparties/001-counterparties-module/README.md).
