# CP-001 — «Контрагенти»: clients and suppliers in one module (Counterparties)

**Status:** accepted by the product owner 2026-12-09; release 1 (expand) implemented 2026-12-09; release 2 (contract) done 2026-12-16. **Date:** 2026-12-09. **Module:** new module `Counterparties`, schema `counterparties`, own migration history `counterparties.__EFMigrationsHistory` ([module rules](../../../standards/module-rules.md), [ADR-0023](../../../architecture/decisions/0023-counterparties-module.md)). Takes over the clients of [CRM-002](../../crm/002-keepincrm-clients/README.md) and the suppliers of [REF-001](../../reference/001-suppliers-keepincrm/README.md); the cards of [CARD-001](../../crm/008-counterparty-cards/README.md) keep working.

## Why

Clients lived in Crm and suppliers in Reference, though the admin shows them together as «Контрагенти» in «Менеджер сервісу» and both come from KeepinCRM. Two KeepinCRM integrations, two option sections and two owners of the same «who we deal with» data made every change to the cards touch two modules. The owner decided on 2026-12-09 that clients and suppliers form one bounded context with its own schema, and that the page moves from «Загальні довідники» to «Менеджер сервісу».

## Scope

In: the `Customer` aggregate (contacts, channels, external identities), the client mutation journal, the KeepinCRM client sync; the `Supplier` aggregate, the KeepinCRM supplier sync, the supplier seed; their endpoints, Contracts and «Журнал дій» descriptions; the data copy; the access catalog entry.

Out: no change of behaviour, request or response shapes, validation messages or error codes (supplier errors keep the `Reference.Supplier.*` codes); finance counterparties of Accounting (`FinanceCounterparty`) stay in Accounting; leads stay in Crm and live only in the separate «Ліди» section (owner, 2026-12-09: «Контрагенти» gets no «Ліди» tab and does not repeat leads); the brevi-web move to the new paths is its own change.

## Requirements

| ID | Rule |
| --- | --- |
| R-01 | One module, `Counterparties`, owns clients and suppliers in schema `counterparties` with its own `CounterpartiesDbContext`, migrations, outbox and the five layers. Other modules read or change them only through `Counterparties.Contracts`. |
| R-02 | Every client and supplier operation keeps its method, request, response, validation and access, under `/api/counterparties/customers...` and `/api/counterparties/suppliers...`; each has `WithName` (`…Counterparty…`, unique camelCase), `WithSummary`, `Produces<T>` and `ProducesProblem`. The OpenAPI schema names stay (`CustomerDetail`, `CrmCustomerPageResponse`, `SupplierRowDTO`, …), so the generated client types do not change. |
| R-03 | The first Counterparties migration copies every row of `crm."Customers"`, `"CustomerContacts"`, `"ContactChannels"`, `"CustomerExternalIdentities"`, `"MutationRequests"` and `reference."Suppliers"` with the same ids, public ids, revisions and timestamps; each identity starts at GREATEST(largest copied id, current value of the matching crm sequence) + 1000 (`IdentityGap`), so an id the previous API still hands out before traffic moves never equals an id of the new module. A second run adds and changes nothing. |
| R-04 | No foreign key crosses schemas. The fabric and accessory rows keep their supplier id column and its index (`IX_FabricsReference_ProviderId`, `IX_GarmentAccessoriesReference_SupplierId`); their foreign keys to `reference."Suppliers"` are dropped. Those keys deleted a supplier's fabrics and accessories with it (`ON DELETE CASCADE`); now a supplier any module names is not deleted: `deleteCounterpartySupplier` asks every registered `ISupplierUsageSource` and answers 409 when one says «in use» (switch the supplier off instead). Reference (fabrics, accessories), Catalog (PPE products, product supplier offers, «Імпорт цін» sources), Warehouse (fabric movements) and Purchasing (purchase messages and invoices) implement it. |
| R-05 | Reference's fabric and accessory forms find the supplier by its exact name through `ISupplierDirectory`; the sheet imports resolve supplier names through `ISupplierRegistry` (same name key as the KeepinCRM sync, «Не вказано» for an empty name). A preview saves nothing; an applied import first saves its new suppliers in Counterparties, then its rows. |
| R-06 | Client and supplier changes still reach «Журнал дій»: `CustomerSaved`, `CustomerContactSaved`, `CustomersMerged` and the new `SupplierRecorded` (created, changed, deleted) are described by `CustomerActivity` and `SupplierActivity` and written to the Counterparties outbox in the same save, with source module `Counterparties`. Imports and syncs are not listed. |
| R-07 | Release 1 keeps `/api/crm/customers...` and `/api/reference/suppliers...` as aliases with the same handlers, access and rate limits, hidden from OpenAPI (`ExcludeFromDescription`, no names). Release 2 removed them (2026-12-16). |
| R-08 | Release 1 does not drop the old tables: `CrmDbContext` and `ReferenceDbContext` no longer map them and their migrations are hand-edited to keep them. Release 2 dropped them (2026-12-16: Crm `DropLegacyCustomerTables`, Reference `DropLegacySuppliersTable`). |
| R-09 | In «Права доступу» the page «Контрагенти» moves from the group «Загальні довідники» to «Менеджер сервісу» (after «Мої завдання»). The key `counterparties` and policy `access:counterparties` stay, so saved roles keep their rights. |
| R-10 | One KeepinCRM integration folder (`Integrations/KeepinCrm/{Clients,Suppliers}`) and one option section `KeepinCrm` serve both syncs; the daily `keepin-clients` and `keepin-suppliers` steps and the «Оновити з KeepinCRM» buttons work as before. |
| R-11 | Shared-kernel ids stay: `CustomerId` (long) and `SupplierId` (int) keep their namespaces; only their owner changes ([ADR-0020](../../../architecture/decisions/0020-shared-kernel-ids-across-modules.md)). |

## Scenarios

| ID | Given / When / Then | Evidence |
| --- | --- | --- |
| SC-01 | Given a database of the previous release with clients and suppliers, when Host.Seed applies the migrations, then `counterparties` holds every row with the same ids, and a new client gets GREATEST(largest copied id, old crm sequence) + 1000. | `CounterpartiesDataCopyTests` |
| SC-02 | Given the copy ran, when the idempotent script runs again, then nothing is added or changed (rows and identity starts). | `CounterpartiesDataCopyTests`, `tools/ci/migrations.py` |
| SC-12 | Given the previous API wrote a client, its contact and channel, a contact of a copied client and a supplier after the copy, when the operator runs [catch-up.sql](catch-up.sql) twice, then each late row is in `counterparties` once under the same parent, and [row-count-check.sql](row-count-check.sql) finds nothing left. | `CounterpartiesDataCopyTests.Catch_up_copies_late_rows_of_the_previous_api_under_the_right_parent_and_is_idempotent` |
| SC-03 | Given a new empty database, when the migrations run, then the copy finds no old tables and does nothing. | every `CounterpartiesDatabaseFixture` test, `tools/ci/migrations.py` |
| SC-04 | Given a manager, when the admin calls `GET /api/counterparties/customers`, then it answers the list; the release 1 alias `/api/crm/customers` answers 404 since release 2. | `CustomerApiTests.New_path_answers_and_the_release_1_alias_is_gone` |
| SC-05 | Given anonymous or a plain user, when the supplier path is called, then 401 or 403. | `ApiAccessTests.Admin_catalogue_write_rejects_anonymous_and_non_staff` |
| SC-06 | Given a sheet import with an unknown supplier, when previewed, then the supplier is listed as new and nothing is saved; when applied, the supplier is saved in Counterparties and the fabric points at it. | `ReferenceSheetImportTests` |
| SC-11 | Given a fabric, accessory, PPE product, price source, fabric movement or purchase invoice names a supplier, when the supplier is deleted, then 409 and nothing is deleted; a supplier nobody uses is deleted with one save. | `DeleteSupplierTests` |
| SC-07 | Given a supplier is created (with every field and switched off) or deleted, then «Журнал дій» gets one entry from Counterparties; a save that changes nothing gets none. | `SupplierActivityTests`, `CustomerActivityTests` |
| SC-08 | Given a КП, task or embroidery calculation names a client, then Crm checks it through `ICustomerDirectory` and stores the same `QuoteCustomer`. | Crm integration tests with `FakeCrmCustomers` |
| SC-09 | Given the KeepinCRM client sync with `RemoveUnlinked`, then a client a КП uses is kept (`ICustomerUsageSource` of Crm). | `KeepinCrmClientSyncTests` |
| SC-13 | Given a database after release 1, when Host.Seed applies release 2, then the old crm client tables (with their identity sequences) and `reference."Suppliers"` are gone, `counterparties` keeps every row, and a second run of the idempotent script changes nothing. | `CounterpartiesDataCopyTests.Release_2_drops_the_old_tables_and_keeps_the_copy`, `tools/ci/migrations.py` |
| SC-14 | Given a database older than release 1 with clients and suppliers, when release 2 is applied, then the Crm and Reference migrations stop with «deploy release 1 first» and keep the rows. | `CounterpartiesDataCopyTests.Release_2_stops_when_release_1_never_copied_the_clients` |
| SC-10 | Given the module graph, then Counterparties references no other module but ActivityLog's Contracts, and no cycle appears. | `CounterpartiesDependencyTests`, `ModuleCompositionTests`, `ContractsDependencyTests` |

## Decisions

- **Own module and schema** (not growing Crm or Reference): see [ADR-0023](../../../architecture/decisions/0023-counterparties-module.md).
- **Contracts and ports.** `Counterparties.Contracts` offers `ICustomerDirectory` (search, lookups, `FindActiveAsync`, `FindActiveByKeepinIdsAsync`, `CustomerRef`), `ISupplierDirectory` (`ListAsync`, `FindByNameAsync`), `ISupplierRegistry` (`ResolveAsync`, `SupplierNameResolution`) and `SupplierInfo`. It declares the ports `ICustomerUsageSource` (ids of clients in use), which Crm implements over its КП, and `ISupplierUsageSource` (is a supplier in use), which Reference (fabrics, accessories), Catalog (PPE products, supplier offers, price sources), Warehouse (fabric movements) and Purchasing (purchase messages) implement; each adapter sits beside the module's existing adapters or repositories, never in a new one-file folder ([ADR-0019](../../../architecture/decisions/0019-module-graph-without-cycles.md)): Crm depends on Counterparties, never the other way.
- **Crm** reads clients through its own port `ICrmCustomerReader` (adapter `Adapters/Counterparties/CrmCustomerReader`), so КП, tasks and embroidery keep their `QuoteCustomer` without a Crm copy of the client table.
- **Accounting, Production, Purchasing, Warehouse, Catalog** switch their adapters from `Crm.Contracts.Customers` / `Reference.Contracts.Suppliers` to `Counterparties.Contracts`. Production keeps its client adapter in `Adapters/Crm/` (that folder is about the sales side; a one-file `Adapters/Counterparties/` is not allowed). Deals (merged from `master` with [DEAL-001](../../deals/001-deals-from-keepincrm/README.md)) reads clients by KeepinCRM id through the same `ICustomerDirectory`; its only adapter folder `Adapters/Crm/` was renamed `Adapters/Counterparties/`.
- **Long names and big lists keep their old behaviour.** `SupplierRegistry` cuts a sheet supplier name to 200 characters before `ResolveSupplierNames` (a new supplier got the cut name in Reference too), and `SupplierDirectory.FindByNameAsync` answers null for a longer form name (no supplier can have it). Crm's `CrmCustomerReader` looks up the clients of old КП in chunks of 5000 KeepinCRM ids (the limit of `GetCustomersByKeepinIds`): one query per chunk, never one per id.
- **One save per command.** `SupplierRepository` overrides Ardalis `Add*`, `Update*` and `Delete*` to only mark changes; every supplier handler and the KeepinCRM supplier sync call `SaveChangesAsync` once ([database rules](../../../standards/database-rules.md) 3.1). Client writes go through `CustomerMutationStore` (one explicit transaction).
- **Error codes.** Supplier and client errors keep `Reference.Supplier.*` and `crm.*` (R-02); `ErrorTests` checks them through an allow-list until a later rename (not part of release 2, TS-10; [module rules](../../../standards/module-rules.md) «Known deviations»).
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

## Idempotency

| Operation | What a repeat does |
| --- | --- |
| client and contact create, revise, merge | `requestId` per attempt; the journal `counterparties."MutationRequests"` (unique `ActorId, Operation, RequestId`) returns the first result; the same key with other data is 409; root revision guards a stale write (unchanged) |
| supplier create | the client gives the id; a repeat with the same id or name is a validation error, no second row |
| supplier update, Brevi fields | target values, so a repeat sets the same values |
| supplier delete | state check: a deleted supplier is 404; a supplier any module uses is 409 |
| KeepinCRM syncs | upsert by KeepinCRM id and name key |
| `ResolveSupplierNames` | finds by name key first, so a repeat creates nothing |
| the data copy | `ON CONFLICT DO NOTHING` on the copied keys; `to_regclass` guards; an identity start is raised only when the new start is higher, so a rerun changes nothing |
| the catch-up ([catch-up.sql](catch-up.sql)) | only ids in the gap `[start - 1000, start)`, children only under a parent already in `counterparties`, `ON CONFLICT DO NOTHING`; a second run adds nothing |

## Data copy (release 1 migrations)

1. `Crm` `MoveCustomersToCounterparties`: model change only; `Up` and `Down` are empty on purpose (old tables stay).
2. `Reference` `MoveSuppliersToCounterparties`: drops `FK_FabricsReference_Suppliers_ProviderId` and `FK_GarmentAccessoriesReference_Suppliers_SupplierId`; keeps `reference."Suppliers"`, the id columns and their indexes. `Down` adds the foreign keys back (needs the reverse copy below first).
3. `Counterparties` `InitialCounterparties`: creates the schema, the tables, indexes (trigram search included) and the outbox, then runs `InitialCounterparties.CopySql`: one `DO` block, each source table guarded by `to_regclass`, `INSERT … SELECT … ORDER BY "Id" ON CONFLICT DO NOTHING` with every column but the computed `SearchText`, and, for each identity table whose crm table exists, `ALTER TABLE … ALTER COLUMN "Id" SET START WITH s RESTART WITH s`, where `s = GREATEST(MAX(crm Id), crm sequence last value) + 1000` (`InitialCounterparties.IdentityGap`; raised only when higher than the current start). The previous API keeps using the crm sequences until traffic moves; its new ids land in the gap `[s - 1000, s)`, which the new API never uses and the catch-up reads. Suppliers have no sequence: the application gives ids, so a late supplier is copied only when its id and name are free. `crm."MutationRequests"` holds only client mutations, so it moves whole.

## Releases and deploy order

**Release 1 (this change, expand).**

1. Backup (the daily one is enough, [backups](../../../operations/data/backups-and-restore.md)).
2. Merge: the deploy runs the Host.Seed job (migrations of Crm, Reference, then Counterparties with the copy), then deploys Host.Api ([deploy](../../../operations/deployment/cloud-run-deploy.md)). Deploy at a quiet time: a client or supplier written by the previous API between the copy and the switch of traffic is not in `counterparties`; the row-count check below finds it and the catch-up copies it.
3. Right after traffic has moved (before managers start editing in the new admin): run [row-count-check.sql](row-count-check.sql); if query 2 shows missing rows, paste [catch-up.sql](catch-up.sql) into psql (one transaction, idempotent) and run the check again. Queries 2–5 must then be empty or zero; a row of query 3 or 5 is copied by hand, a row of query 4 means the previous API used up the 1000-id gap (stop and raise the identity). Run the catch-up only in this window: a late contact or supplier that the new admin later deletes would come back on a later run.
4. The admin keeps working through the aliases; brevi-web then moves to `/api/counterparties/...` and the «Менеджер сервісу» menu group.

**Release 2 (contract, done 2026-12-16).** The owner confirmed release 1 in production, and brevi-web `master` calls only `/api/counterparties/...`.

1. The aliases `/api/crm/customers...` and `/api/reference/suppliers...` are removed (endpoint snapshot updated; OpenAPI unchanged, they were hidden).
2. Crm `DropLegacyCustomerTables` drops `crm."ContactChannels"`, `"CustomerExternalIdentities"`, `"CustomerContacts"`, `"MutationRequests"` and `"Customers"` (`DROP TABLE IF EXISTS`, children first; their identity sequences belong to the columns and go with them). Nothing else in `crm` references them, and Crm no longer uses `MutationRequests`: it held only client mutations, now in `counterparties."MutationRequests"`.
3. Reference `DropLegacySuppliersTable` drops `reference."Suppliers"` (no sequence: the application gives supplier ids; its foreign keys went in release 1).
4. Both first check, in a `DO` block, that a database whose old table still has rows already has the `counterparties` table; otherwise they raise «deploy release 1 first» and the deploy stops with nothing dropped. A new database has empty old tables, so it migrates straight through, and the copy in `InitialCounterparties` then finds no old tables.
5. Deploy: backup (the daily one is enough), then merge; Host.Seed applies the drops, then Host.Api deploys. The release 1 API does not read the old tables, so the order is safe.
6. Rollback: `Down` of both migrations recreates only the empty tables (so earlier `Down` steps still run on a test database). The release 1 reverse copy is no longer possible ([rollback runbook](#rollback-runbook)); going back past release 2 means restoring a [backup](../../../operations/data/backups-and-restore.md).

## Row-count check

Release 1 only; kept as history (the old tables are gone since release 2). [row-count-check.sql](row-count-check.sql), read-only: (1) rows per table, old and new; (2) old rows missing in `counterparties` per table, zero after the catch-up; (3) reference suppliers without the same id and name in `counterparties`; (4) old ids at or past the new identity start (the gap is used up); (5) clients the previous API changed after the copy. Right after the deploy old = new; later new >= old (new rows go only to `counterparties`).

## Rollback runbook

Since release 2 (2026-12-16) the old tables are gone, so the release 1 reverse copy (copy `counterparties` back into `crm` and `reference`, restore the supplier foreign keys, forget the release 1 migrations; see the git history of this file) no longer applies. To go back past release 2, stop writes and restore a backup taken before the deploy ([backups and restore](../../../operations/data/backups-and-restore.md)), then deploy the previous release.

## Risks

- Writes by the previous API between the copy and the traffic switch: new client rows get crm ids in the 1000-id gap, so they never collide with ids of the new module; the row-count check finds them and [catch-up.sql](catch-up.sql) copies them under the same parent. A changed existing client (query 5), a supplier whose id or name the new API already used (query 3) and a row the previous API deleted need a manual fix. More than 1000 new rows of one table in the window would reach the new ids (query 4).
- An applied sheet import saves its new suppliers in Counterparties before its fabrics; if the fabric save fails, the suppliers stay (harmless, a rerun finds them by name).
- Release 2 removes the only other copy of the clients and suppliers: rows that the release 1 catch-up never copied are lost with the old tables (the owner confirmed release 1 in production before release 2), and a rollback past release 2 needs a backup.

## Tasks

| ID | Task | State |
| --- | --- | --- |
| TS-01 | Module skeleton, solution folders, Host.Api / Host.Seed / Dockerfiles | done |
| TS-02 | Move domain, application, infrastructure, endpoints; namespaces; one KeepinCRM folder and options | done |
| TS-03 | Contracts and ports; switch Crm, Reference, Accounting, Production, Purchasing, Warehouse, Catalog, jobs | done |
| TS-04 | Access catalog group | done |
| TS-05 | Migrations and data copy; hand-edited Crm and Reference migrations | done |
| TS-06 | Tests moved; new architecture, alias, copy and activity tests; endpoint snapshot; OpenAPI | done |
| TS-07 | Docs: ADR-0023, C4, maps, feature cards, data model | done |
| TS-08 | Release 2: remove aliases, drop old tables | done 2026-12-16 |
| TS-09 | Audit fixes of 2026-12-09: identity gap and [catch-up.sql](catch-up.sql), rollback forgets the migrations, one save per supplier command, supplier use in Catalog, Warehouse and Purchasing, error-code allow-list, long names and КП import chunks, one journal entry per supplier save, shared supplier specs | done |
| TS-10 | Rename the kept `crm.*` and `Reference.Supplier.*` error codes to `Counterparties.*` and drop the `ErrorTests` allow-list (split from TS-08; brevi-web `master` matches none of these codes) | planned |

## Verification

`dotnet test tests/UnitTests/UnitTests.csproj --filter "FullyQualifiedName~UnitTests.Counterparties|FullyQualifiedName~UnitTests.Reference|FullyQualifiedName~UnitTests.Crm|FullyQualifiedName~UnitTests.Catalog|FullyQualifiedName~UnitTests.Warehouse|FullyQualifiedName~UnitTests.Purchasing|FullyQualifiedName~UnitTests.Platform.Errors"`, `dotnet test tests/ArchitectureTests/ArchitectureTests.csproj`, `dotnet test tests/HostApiTests/HostApiTests.csproj`, `dotnet test tests/IntegrationTests/IntegrationTests.csproj --filter "FullyQualifiedName~IntegrationTests.Counterparties|FullyQualifiedName~IntegrationTests.Crm|FullyQualifiedName~IntegrationTests.Reference"` (with `BREVIERP_CRM_TEST_CONNECTION` and `BREVIERP_CATALOG_TEST_CONNECTION`), `python3 tools/ci/migrations.py`, `python3 tools/docs/check_module_maps.py`.
