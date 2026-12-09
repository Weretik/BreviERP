# CP-001 — «Контрагенти»: clients and suppliers in one module (Counterparties)

**Status:** accepted by the product owner 2026-12-09; release 1 (expand) implemented 2026-12-09; release 2 (contract) planned. **Date:** 2026-12-09. **Module:** new module `Counterparties`, schema `counterparties`, own migration history `counterparties.__EFMigrationsHistory` ([module rules](../../../standards/module-rules.md), [ADR-0022](../../../architecture/decisions/0022-counterparties-module.md)). Takes over the clients of [CRM-002](../../crm/002-keepincrm-clients/README.md) and the suppliers of [REF-001](../../reference/001-suppliers-keepincrm/README.md); the cards of [CARD-001](../../crm/008-counterparty-cards/README.md) keep working.

## Why

Clients lived in Crm and suppliers in Reference, though the admin shows them together as «Контрагенти» in «Менеджер сервісу» and both come from KeepinCRM. Two KeepinCRM integrations, two option sections and two owners of the same «who we deal with» data made every change to the cards touch two modules. The owner decided on 2026-12-09 that clients and suppliers form one bounded context with its own schema, and that the page moves from «Загальні довідники» to «Менеджер сервісу».

## Scope

In: the `Customer` aggregate (contacts, channels, external identities), the client mutation journal, the KeepinCRM client sync; the `Supplier` aggregate, the KeepinCRM supplier sync, the supplier seed; their endpoints, Contracts and «Журнал дій» descriptions; the data copy; the access catalog entry.

Out: no change of behaviour, request or response shapes, validation messages or error codes (supplier errors keep the `Reference.Supplier.*` codes); finance counterparties of Accounting (`FinanceCounterparty`) stay in Accounting; leads stay in Crm; the brevi-web move to the new paths is its own change.

## Requirements

| ID | Rule |
| --- | --- |
| R-01 | One module, `Counterparties`, owns clients and suppliers in schema `counterparties` with its own `CounterpartiesDbContext`, migrations, outbox and the five layers. Other modules read or change them only through `Counterparties.Contracts`. |
| R-02 | Every client and supplier operation keeps its method, request, response, validation and access, under `/api/counterparties/customers...` and `/api/counterparties/suppliers...`; each has `WithName` (`…Counterparty…`, unique camelCase), `WithSummary`, `Produces<T>` and `ProducesProblem`. The OpenAPI schema names stay (`CustomerDetail`, `CrmCustomerPageResponse`, `SupplierRowDTO`, …), so the generated client types do not change. |
| R-03 | The first Counterparties migration copies every row of `crm."Customers"`, `"CustomerContacts"`, `"ContactChannels"`, `"CustomerExternalIdentities"`, `"MutationRequests"` and `reference."Suppliers"` with the same ids, public ids, revisions and timestamps; the identity sequences continue after the largest copied id. A second run adds and changes nothing. |
| R-04 | No foreign key crosses schemas. The fabric and accessory rows keep their supplier id column and its index (`IX_FabricsReference_ProviderId`, `IX_GarmentAccessoriesReference_SupplierId`); their foreign keys to `reference."Suppliers"` are dropped. Those keys deleted a supplier's fabrics and accessories with it (`ON DELETE CASCADE`); now a supplier they name is not deleted: `deleteCounterpartySupplier` answers 409 through the port `ISupplierUsageSource`, which Reference implements (switch the supplier off instead). |
| R-05 | Reference's fabric and accessory forms find the supplier by its exact name through `ISupplierDirectory`; the sheet imports resolve supplier names through `ISupplierRegistry` (same name key as the KeepinCRM sync, «Не вказано» for an empty name). A preview saves nothing; an applied import first saves its new suppliers in Counterparties, then its rows. |
| R-06 | Client and supplier changes still reach «Журнал дій»: `CustomerSaved`, `CustomerContactSaved`, `CustomersMerged` and the new `SupplierRecorded` (created, changed, deleted) are described by `CustomerActivity` and `SupplierActivity` and written to the Counterparties outbox in the same save, with source module `Counterparties`. Imports and syncs are not listed. |
| R-07 | Release 1 keeps `/api/crm/customers...` and `/api/reference/suppliers...` as aliases with the same handlers, access and rate limits, hidden from OpenAPI (`ExcludeFromDescription`, no names). Release 2 removes them. |
| R-08 | Release 1 does not drop the old tables: `CrmDbContext` and `ReferenceDbContext` no longer map them and their migrations are hand-edited to keep them. Release 2 drops them. |
| R-09 | In «Права доступу» the page «Контрагенти» moves from the group «Загальні довідники» to «Менеджер сервісу» (after «Мої завдання»). The key `counterparties` and policy `access:counterparties` stay, so saved roles keep their rights. |
| R-10 | One KeepinCRM integration folder (`Integrations/KeepinCrm/{Clients,Suppliers}`) and one option section `KeepinCrm` serve both syncs; the daily `keepin-clients` and `keepin-suppliers` steps and the «Оновити з KeepinCRM» buttons work as before. |
| R-11 | Shared-kernel ids stay: `CustomerId` (long) and `SupplierId` (int) keep their namespaces; only their owner changes ([ADR-0020](../../../architecture/decisions/0020-shared-kernel-ids-across-modules.md)). |

## Scenarios

| ID | Given / When / Then | Evidence |
| --- | --- | --- |
| SC-01 | Given a database of the previous release with clients and suppliers, when Host.Seed applies the migrations, then `counterparties` holds every row with the same ids, and a new client gets the next id after the largest copied one. | `CounterpartiesDataCopyTests` |
| SC-02 | Given the copy ran, when the idempotent script runs again, then nothing is added or changed. | `CounterpartiesDataCopyTests`, `tools/ci/migrations.py` |
| SC-03 | Given a new empty database, when the migrations run, then the copy finds no old tables and does nothing. | every `CounterpartiesDatabaseFixture` test, `tools/ci/migrations.py` |
| SC-04 | Given a manager, when the admin calls `GET /api/counterparties/customers` or the old `/api/crm/customers`, then both answer the same list. | `CustomerApiTests.New_path_and_release_1_alias_reach_the_same_list` |
| SC-05 | Given anonymous or a plain user, when either supplier path is called, then 401 or 403. | `ApiAccessTests.Admin_catalogue_write_rejects_anonymous_and_non_staff` |
| SC-06 | Given a sheet import with an unknown supplier, when previewed, then the supplier is listed as new and nothing is saved; when applied, the supplier is saved in Counterparties and the fabric points at it. | `ReferenceSheetImportTests` |
| SC-11 | Given a fabric names a supplier, when the supplier is deleted, then 409 and nothing is deleted; a supplier nobody uses is deleted. | `DeleteSupplierTests` |
| SC-07 | Given a supplier is created or deleted, then «Журнал дій» gets one entry from Counterparties. | `SupplierActivityTests`, `CustomerActivityTests` |
| SC-08 | Given a КП, task or embroidery calculation names a client, then Crm checks it through `ICustomerDirectory` and stores the same `QuoteCustomer`. | Crm integration tests with `FakeCrmCustomers` |
| SC-09 | Given the KeepinCRM client sync with `RemoveUnlinked`, then a client a КП uses is kept (`ICustomerUsageSource` of Crm). | `KeepinCrmClientSyncTests` |
| SC-10 | Given the module graph, then Counterparties references no other module but ActivityLog's Contracts, and no cycle appears. | `CounterpartiesDependencyTests`, `ModuleCompositionTests`, `ContractsDependencyTests` |

## Decisions

- **Own module and schema** (not growing Crm or Reference): see [ADR-0022](../../../architecture/decisions/0022-counterparties-module.md).
- **Contracts and ports.** `Counterparties.Contracts` offers `ICustomerDirectory` (search, lookups, `FindActiveAsync`, `FindActiveByKeepinIdsAsync`, `CustomerRef`), `ISupplierDirectory` (`ListAsync`, `FindByNameAsync`), `ISupplierRegistry` (`ResolveAsync`, `SupplierNameResolution`) and `SupplierInfo`. It declares the ports `ICustomerUsageSource` (ids of clients in use), which Crm implements over its КП, and `ISupplierUsageSource` (is a supplier in use), which Reference implements over fabrics and accessories ([ADR-0019](../../../architecture/decisions/0019-module-graph-without-cycles.md)): Crm depends on Counterparties, never the other way.
- **Crm** reads clients through its own port `ICrmCustomerReader` (adapter `Adapters/Counterparties/CrmCustomerReader`), so КП, tasks and embroidery keep their `QuoteCustomer` without a Crm copy of the client table.
- **Accounting, Production, Purchasing, Warehouse, Catalog** switch their adapters from `Crm.Contracts.Customers` / `Reference.Contracts.Suppliers` to `Counterparties.Contracts`. Production keeps its client adapter in `Adapters/Crm/` (that folder is about the sales side; a one-file `Adapters/Counterparties/` is not allowed).
- **Jobs.** `CatalogImport` writes suppliers through a `CounterpartiesDbContext` on the same connection and transaction and locks `counterparties."Suppliers"`; `SewingPricing` reads supplier names from it.
- **Hosts.** Host.Api and Host.Seed register Counterparties after Crm and Reference, so its migration runs after theirs.

## Rate limits

| Endpoint (operation id) | Decision |
| --- | --- |
| `getCounterpartyCustomers`, `getCounterpartyCustomer`, `getCounterpartySuppliers` | global soft limit: signed-in staff reads |
| `createCounterpartyCustomer`, `reviseCounterpartyCustomer`, `createCounterpartyCustomerContact`, `reviseCounterpartyCustomerContact` | global soft limit: signed-in staff writes with a `requestId` |
| `mergeCounterpartyCustomers` | global soft limit: Admin only |
| `createCounterpartySupplier`, `updateCounterpartySupplier`, `updateCounterpartySupplierBreviFields`, `deleteCounterpartySupplier` | global soft limit: signed-in staff writes |
| `syncCounterpartyCustomersFromKeepinCrm`, `syncCounterpartySuppliersFromKeepinCrm` | `HeavyOperation` (`RequireRateLimiting`): each calls KeepinCRM page by page; plus the «Редагування» action |
| the release 1 aliases | the same as their new path (same `Map` call) |

## Idempotency

| Operation | What a repeat does |
| --- | --- |
| client and contact create, revise, merge | `requestId` per attempt; the journal `counterparties."MutationRequests"` (unique `ActorId, Operation, RequestId`) returns the first result; the same key with other data is 409; root revision guards a stale write (unchanged) |
| supplier create | the client gives the id; a repeat with the same id or name is a validation error, no second row |
| supplier update, Brevi fields | target values, so a repeat sets the same values |
| supplier delete | state check: a deleted supplier is 404; a supplier in use is 409 |
| KeepinCRM syncs | upsert by KeepinCRM id and name key |
| `ResolveSupplierNames` | finds by name key first, so a repeat creates nothing |
| the data copy | `ON CONFLICT DO NOTHING` on the copied keys; `to_regclass` guards; `setval(max + 1)` |

## Data copy (release 1 migrations)

1. `Crm` `MoveCustomersToCounterparties`: model change only; `Up` and `Down` are empty on purpose (old tables stay).
2. `Reference` `MoveSuppliersToCounterparties`: drops `FK_FabricsReference_Suppliers_ProviderId` and `FK_GarmentAccessoriesReference_Suppliers_SupplierId`; keeps `reference."Suppliers"`, the id columns and their indexes. `Down` adds the foreign keys back (needs the reverse copy below first).
3. `Counterparties` `InitialCounterparties`: creates the schema, the tables, indexes (trigram search included) and the outbox, then runs `InitialCounterparties.CopySql`: one `DO` block, each source table guarded by `to_regclass`, `INSERT … SELECT … ORDER BY "Id" ON CONFLICT DO NOTHING` with every column but the computed `SearchText`, and `setval(pg_get_serial_sequence(...), COALESCE(MAX("Id"), 0) + 1, false)` for the identity tables (suppliers have no sequence: the application gives ids). `crm."MutationRequests"` holds only client mutations, so it moves whole.

## Releases and deploy order

**Release 1 (this change, expand).**

1. Backup (the daily one is enough, [backups](../../../operations/data/backups-and-restore.md)).
2. Merge: the deploy runs the Host.Seed job (migrations of Crm, Reference, then Counterparties with the copy), then deploys Host.Api ([deploy](../../../operations/deployment/cloud-run-deploy.md)). Deploy at a quiet time: a client or supplier written by the previous API between the copy and the switch of traffic is not in `counterparties`; the row-count check below finds it and the catch-up re-runs the copy.
3. After deploy: run the row-count check; if counts differ, run `InitialCounterparties.CopySql` again (catch-up, idempotent) and check again.
4. The admin keeps working through the aliases; brevi-web then moves to `/api/counterparties/...` and the «Менеджер сервісу» menu group.

**Release 2 (contract, after brevi-web uses only the new paths for one release).** Remove the aliases; a migration in Crm drops `crm."ContactChannels"`, `"CustomerExternalIdentities"`, `"CustomerContacts"`, `"MutationRequests"`, `"Customers"`; one in Reference drops `reference."Suppliers"`; remove this rollback section's reverse copy.

## Row-count check

```sql
SELECT 'customers' AS t, (SELECT count(*) FROM crm."Customers") AS old, (SELECT count(*) FROM counterparties."Customers") AS new
UNION ALL SELECT 'contacts', (SELECT count(*) FROM crm."CustomerContacts"), (SELECT count(*) FROM counterparties."CustomerContacts")
UNION ALL SELECT 'channels', (SELECT count(*) FROM crm."ContactChannels"), (SELECT count(*) FROM counterparties."ContactChannels")
UNION ALL SELECT 'identities', (SELECT count(*) FROM crm."CustomerExternalIdentities"), (SELECT count(*) FROM counterparties."CustomerExternalIdentities")
UNION ALL SELECT 'mutations', (SELECT count(*) FROM crm."MutationRequests"), (SELECT count(*) FROM counterparties."MutationRequests")
UNION ALL SELECT 'suppliers', (SELECT count(*) FROM reference."Suppliers"), (SELECT count(*) FROM counterparties."Suppliers");
-- Right after the deploy old = new. Later new >= old (new rows go only to counterparties).
SELECT o."Id" FROM crm."Customers" o JOIN counterparties."Customers" n USING ("Id")
WHERE o."Revision" <> n."Revision" AND o."UpdatedAt" > n."UpdatedAt"; -- must be empty: a client changed by the old API after the copy
```

## Rollback runbook

To go back to the previous release after clients or suppliers were changed in release 1:

1. Stop writes: route traffic to the previous Host.Api revision (Cloud Run «Manage traffic»), or scale the new one to zero.
2. Copy the current rows back, in one transaction (old tables are not referenced by any foreign key, so a reload is safe):

```sql
BEGIN;
DELETE FROM crm."ContactChannels"; DELETE FROM crm."CustomerExternalIdentities";
DELETE FROM crm."CustomerContacts"; DELETE FROM crm."MutationRequests"; DELETE FROM crm."Customers";
INSERT INTO crm."Customers" ("Id", "PublicId", "Kind", "DisplayName", "NormalizedName", "LegalName", "TaxIdentity", "OwnerId", "Active", "Revision", "CreatedAt", "UpdatedAt", "MergedIntoId", "KeepinSyncedAt")
SELECT "Id", "PublicId", "Kind", "DisplayName", "NormalizedName", "LegalName", "TaxIdentity", "OwnerId", "Active", "Revision", "CreatedAt", "UpdatedAt", "MergedIntoId", "KeepinSyncedAt" FROM counterparties."Customers" ORDER BY "Id";
INSERT INTO crm."CustomerContacts" ("Id", "PublicId", "CustomerId", "Name", "Position", "Active", "IsPrimary")
SELECT "Id", "PublicId", "CustomerId", "Name", "Position", "Active", "IsPrimary" FROM counterparties."CustomerContacts" ORDER BY "Id";
INSERT INTO crm."ContactChannels" ("Id", "ContactId", "Kind", "Value", "NormalizedValue")
SELECT "Id", "ContactId", "Kind", "Value", "NormalizedValue" FROM counterparties."ContactChannels" ORDER BY "Id";
INSERT INTO crm."CustomerExternalIdentities" ("Id", "CustomerId", "Source", "Type", "ExternalId")
SELECT "Id", "CustomerId", "Source", "Type", "ExternalId" FROM counterparties."CustomerExternalIdentities" ORDER BY "Id";
INSERT INTO crm."MutationRequests" ("Id", "ActorId", "Operation", "RequestId", "PayloadHash", "CustomerPublicId", "IntentJson", "ResponseJson", "CreatedAt")
SELECT "Id", "ActorId", "Operation", "RequestId", "PayloadHash", "CustomerPublicId", "IntentJson", "ResponseJson", "CreatedAt" FROM counterparties."MutationRequests" ORDER BY "Id";
SELECT setval(pg_get_serial_sequence('crm."' || t || '"', 'Id'), COALESCE(m, 0) + 1, false)
FROM (VALUES ('Customers', (SELECT max("Id") FROM crm."Customers")), ('CustomerContacts', (SELECT max("Id") FROM crm."CustomerContacts")),
             ('ContactChannels', (SELECT max("Id") FROM crm."ContactChannels")), ('CustomerExternalIdentities', (SELECT max("Id") FROM crm."CustomerExternalIdentities")),
             ('MutationRequests', (SELECT max("Id") FROM crm."MutationRequests"))) AS s(t, m);
DELETE FROM reference."Suppliers";
INSERT INTO reference."Suppliers" ("Id", "Name", "Link", "ContactPerson", "PhoneNumber", "Email", "PurchaseCategories", "Tags", "IsActive", "Notes", "KeepinCrmId", "KeepinSyncedAt")
SELECT "Id", "Name", "Link", "ContactPerson", "PhoneNumber", "Email", "PurchaseCategories", "Tags", "IsActive", "Notes", "KeepinCrmId", "KeepinSyncedAt" FROM counterparties."Suppliers" ORDER BY "Id";
COMMIT;
```

3. Put the supplier foreign keys back (the `Down` of `MoveSuppliersToCounterparties`), so the previous model and database agree:

```sql
ALTER TABLE reference."FabricsReference" ADD CONSTRAINT "FK_FabricsReference_Suppliers_ProviderId"
  FOREIGN KEY ("ProviderId") REFERENCES reference."Suppliers" ("Id") ON DELETE CASCADE;
ALTER TABLE reference."GarmentAccessoriesReference" ADD CONSTRAINT "FK_GarmentAccessoriesReference_Suppliers_SupplierId"
  FOREIGN KEY ("SupplierId") REFERENCES reference."Suppliers" ("Id") ON DELETE CASCADE;
```

4. Deploy the previous release. Its migrators do not know the three new migrations and leave them in the history; the `counterparties` schema stays unused. To deploy release 1 again later, delete the `counterparties` schema first (`DROP SCHEMA counterparties CASCADE`), so the copy runs once more from the old tables.

`ReferencePricingRevisionTests` runs steps 2 (suppliers) and the `Down` of step 3 on a test database.

## Risks

- Writes by the previous API between the copy and the traffic switch: found by the row-count check, fixed by the catch-up run (only new rows; a changed existing row needs a manual copy — the second query lists them).
- An applied sheet import saves its new suppliers in Counterparties before its fabrics; if the fabric save fails, the suppliers stay (harmless, a rerun finds them by name).
- Old tables are a stale copy from the deploy on; nothing reads them. Release 2 drops them.

## Tasks

| ID | Task | State |
| --- | --- | --- |
| TS-01 | Module skeleton, solution folders, Host.Api / Host.Seed / Dockerfiles | done |
| TS-02 | Move domain, application, infrastructure, endpoints; namespaces; one KeepinCRM folder and options | done |
| TS-03 | Contracts and ports; switch Crm, Reference, Accounting, Production, Purchasing, Warehouse, Catalog, jobs | done |
| TS-04 | Access catalog group | done |
| TS-05 | Migrations and data copy; hand-edited Crm and Reference migrations | done |
| TS-06 | Tests moved; new architecture, alias, copy and activity tests; endpoint snapshot; OpenAPI | done |
| TS-07 | Docs: ADR-0022, C4, maps, feature cards, data model | done |
| TS-08 | Release 2: remove aliases, drop old tables | planned |

## Verification

`dotnet test tests/UnitTests/UnitTests.csproj --filter "FullyQualifiedName~UnitTests.Counterparties|FullyQualifiedName~UnitTests.Reference|FullyQualifiedName~UnitTests.Crm"`, `dotnet test tests/ArchitectureTests/ArchitectureTests.csproj`, `dotnet test tests/HostApiTests/HostApiTests.csproj`, `dotnet test tests/IntegrationTests/IntegrationTests.csproj --filter "FullyQualifiedName~IntegrationTests.Counterparties|FullyQualifiedName~IntegrationTests.Crm"` (with `BREVIERP_CRM_TEST_CONNECTION`), `python3 tools/ci/migrations.py`, `python3 tools/docs/check_module_maps.py`.
