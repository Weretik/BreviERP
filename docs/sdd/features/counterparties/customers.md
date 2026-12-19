# Clients

**Static code review:** 2026-12-13. **Module:** counterparties (moved from Crm by [CP-001](../../specs/counterparties/001-counterparties-module/README.md)).

Customer/contact master with clients from KeepinCRM. Staff with the `Counterparties` page right («Контрагенти», group «Менеджер сервісу») create, read, search/page, revise and deactivate customers and contacts. Admin-only merge keeps victim roots and audit while moving contacts and external identities to the survivor. Exact external identities are unique; similar names or shared emails never auto-merge. A Manager reads and writes owned clients. Every mutation has requestId replay and a root revision; the successful intent/result audit is stored in the same transaction (`counterparties."MutationRequests"`). There is no destructive customer/contact delete API. Clients come from KeepinCRM: the daily `keepin-clients` step and `POST /api/counterparties/customers/keepin-sync` refresh them by KeepinCRM ID ([CRM-002](../../specs/crm/002-keepincrm-clients/README.md), [runbook](../../operations/jobs/sync-job.md#keepin-clients)). Domain events reach «Журнал дій» through the module outbox. Since [CP-002](../../specs/counterparties/002-keepincrm-full-client-cards/README.md) the sync brings the whole KeepinCRM card (each contact person with their phones, notes, the KeepinCRM creation date) and keeps what was changed in Brevi; every change of a card, by staff or by the sync, writes a history line (when, who, field before and after) that the card reads from `GET …/{customerId}/history`; notes come from `GET …/{customerId}/notes`, and «Додати нотатку» (`POST …/{customerId}/notes`, requestId journal) adds a note with the date and the author's name (19.12.2026). `ICustomerDirectory.FindLinkKeysAsync` gives other modules the card's link keys: the client and every client merged into it (ids, public ids, names), so the tabs «Завдання в цех» and «Угоди» also list records made before a merge or moved from an old system with a name or КП number only (CARD-001 R-04).

Routes: `/api/counterparties/customers...` and `/api/counterparties/customers/{customerId}/contacts...`. The old `/api/crm/customers...` aliases were removed in CP-001 release 2 (2026-12-16).

## Code structure

```text
src/Modules/Counterparties/
  Counterparties.Domain/Counterparties.Domain/Customers/
    Customer.cs                       root invariants/revision/merge (partial class)
    Identifiers/                      typed long keys and int actor reference
    Contacts/                         contact and channel validation, contact snapshot for history
    ExternalIdentities/               exact source identity
    History/                          CustomerChange line, ChangeAuthor, field diff, Customer.History.cs (CP-002 R-06)
    Notes/                            CustomerNote, Customer.Notes.cs (CP-002 R-03)
    Sources/                          SourceFingerprint, SourceSyncOutcome, Customer.Sources.cs: KeepinCRM rules (R-01–R-05)
  Counterparties.Application/Counterparties.Application/
    Abstractions/Customers/           transaction session, mutation store and read ports; Views/ detail records; KeepinCrm/ client source and sync store
    Features/Customers/
      Queries/GetCustomer/, GetCustomers/                 scoped SQL detail and page projections
      Queries/GetCustomerHistory/, GetCustomerNotes/      card tabs «Історія змін» (author names via IActivityActorNames) and «Нотатки»
      Queries/GetCustomerLookup/, GetCustomersByKeepinIds/, GetCustomersByTaxIds/, GetCustomerInternalId/, GetActiveCustomer/, GetCustomerLinkKeys/   reads for other modules
      Commands/CreateCustomer/, ReviseCustomer/, SaveCustomerContact/, MergeCustomers/, AddCustomerNote/
      Commands/SyncKeepinCrmClients/  KeepinCRM → Brevi client sync: Results/ (run, result, identity and source keys), Source/ (snapshots), Mapping/ (client, contacts, one card)
      Shared/                         Inputs/, Mapping/ (domain to detail), Specs/ (card access for the tabs)
    Features/Activity/EventHandlers/  CustomerActivity and SupplierActivity for «Журнал дій»
  Counterparties.Contracts/Counterparties.Contracts/Customers/   ICustomerDirectory (other modules), ICustomerUsageSource (port Crm implements: the KeepinCRM sync hides a client a КП uses instead of deleting it)
  Counterparties.Infrastructure/Counterparties.Infrastructure/
    Contracts/Customers/CustomerDirectory.cs
    Persistence/Repositories/Customers/  read repository, write session and root locks, mutation journal (idempotency), KeepinCRM sync store
    Persistence/Repositories/CustomerTimeline/  history and notes read repositories
    Persistence/Configurations/Customers/, CustomerTimeline/, Persistence/Migrations/  schema counterparties
    Integrations/KeepinCrm/Clients/   KeepinCRM clients source on the shared KeepinCrmPageClient (BuildingBlocks); Parsing/ (client row, contacts, notes, JSON helpers); the sync holds the shared KeepinCRM read lock
  Counterparties.Api/Counterparties.Api/
    Access/                           CounterpartiesAccess policy, CustomerActorClaims
    Endpoints/Customers/
      CustomersEndpoints.cs           group /api/counterparties/customers
      CustomerContactsEndpoints.cs    group …/{customerId}/contacts
      {CreateCustomer,CreateCustomerContact,GetCustomer,GetCustomerHistory,GetCustomerNotes,GetCustomers,MergeCustomers,ReviseCustomer,ReviseCustomerContact,Shared,SyncCustomersFromKeepinCrm}/
```

```mermaid
flowchart LR
  API[Customer endpoints] --> CQRS[Application handlers and validators]
  CQRS --> Root[Customer/contact invariants]
  CQRS --> Read[Scoped SQL specifications]
  CQRS --> Write[Mutation transaction port]
  Read --> PG[(counterparties schema)]
  Write --> Lock[Root/request locks and revision check]
  Lock --> PG
  Lock --> Audit[CustomerMutationJournal: replay and atomic audit]
  Audit --> PG
  Crm[Crm КП, tasks, embroidery] -->|ICustomerDirectory| CQRS
  Others[Production, Accounting, Deals, Telephony] -->|ICustomerDirectory| CQRS
```

[API contract](../../contracts/openapi.json), [database ownership](../../architecture/data-model/counterparties.md), [local migration job](../../operations/data/crm-clients.md).

## Tests

- Rules, validation, activity, history, KeepinCRM card sync and parser: `dotnet test tests/UnitTests/UnitTests.csproj --filter FullyQualifiedName~UnitTests.Counterparties.Customers` (`History/`, `KeepinCrm/`).
- PostgreSQL (persistence, API, KeepinCRM and tax-id lookups), the data copy from `crm` and the drop of the old tables: `dotnet test tests/IntegrationTests/IntegrationTests.csproj --filter FullyQualifiedName~IntegrationTests.Counterparties` with `BREVIERP_CRM_TEST_CONNECTION` pointing at a local PostgreSQL.
- Module boundaries: `tests/ArchitectureTests/Modules/Office/CounterpartiesDependencyTests.cs`.
