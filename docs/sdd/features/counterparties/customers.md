# Clients

**Static code review:** 2026-12-09. **Module:** counterparties (moved from Crm by [CP-001](../../specs/counterparties/001-counterparties-module/README.md)).

Customer/contact master with clients from KeepinCRM. Staff with the `Counterparties` page right («Контрагенти», group «Менеджер сервісу») create, read, search/page, revise and deactivate customers and contacts. Admin-only merge keeps victim roots and audit while moving contacts and external identities to the survivor. Exact external identities are unique; similar names or shared emails never auto-merge. A Manager reads and writes owned clients. Every mutation has requestId replay and a root revision; the successful intent/result audit is stored in the same transaction (`counterparties."MutationRequests"`). There is no destructive customer/contact delete API. Clients come from KeepinCRM: the daily `keepin-clients` step and `POST /api/counterparties/customers/keepin-sync` refresh them by KeepinCRM ID ([CRM-002](../../specs/crm/002-keepincrm-clients/README.md), [runbook](../../operations/jobs/sync-job.md#keepin-clients)). Domain events reach «Журнал дій» through the module outbox.

Routes: `/api/counterparties/customers...` and `/api/counterparties/customers/{customerId}/contacts...`. The old `/api/crm/customers...` paths stay as hidden aliases until release 2 of CP-001.

## Code structure

```text
src/Modules/Counterparties/
  Counterparties.Domain/Counterparties.Domain/Customers/
    Customer.cs                       root invariants/revision/merge
    Identifiers/                      typed long keys and int actor reference
    Contacts/                         contact and channel validation
    ExternalIdentities/               exact source identity
  Counterparties.Application/Counterparties.Application/
    Abstractions/Customers/           transaction session, mutation store and read ports; Views/ detail records; KeepinCrm/ client source and sync store
    Features/Customers/
      Queries/GetCustomer/, GetCustomers/                 scoped SQL detail and page projections
      Queries/GetCustomerLookup/, GetCustomersByKeepinIds/, GetCustomersByTaxIds/, GetCustomerInternalId/, GetActiveCustomer/   reads for other modules
      Commands/CreateCustomer/, ReviseCustomer/, SaveCustomerContact/, MergeCustomers/
      Commands/SyncKeepinCrmClients/  KeepinCRM → Brevi client sync
      Shared/                         Inputs/, Mapping/ (domain to detail)
    Features/Activity/EventHandlers/  CustomerActivity and SupplierActivity for «Журнал дій»
  Counterparties.Contracts/Counterparties.Contracts/Customers/   ICustomerDirectory (other modules), ICustomerUsageSource (port Crm implements: the KeepinCRM sync hides a client a КП uses instead of deleting it)
  Counterparties.Infrastructure/Counterparties.Infrastructure/
    Contracts/Customers/CustomerDirectory.cs
    Persistence/Repositories/Customers/  read repository, write session and root locks, mutation journal (idempotency), KeepinCRM sync store
    Persistence/Configurations/Customers/, Persistence/Migrations/  schema counterparties
    Integrations/KeepinCrm/Clients/   KeepinCRM clients source on the shared KeepinCrmPageClient (BuildingBlocks) and parser (KeepinCrmOptions); the sync holds the shared KeepinCRM read lock
  Counterparties.Api/Counterparties.Api/
    Access/                           CounterpartiesAccess policy, CustomerActorClaims
    Endpoints/Customers/
      CustomersEndpoints.cs           group /api/counterparties/customers (+ alias /api/crm/customers)
      CustomerContactsEndpoints.cs    group …/{customerId}/contacts (+ alias)
      {CreateCustomer,CreateCustomerContact,GetCustomer,GetCustomers,MergeCustomers,ReviseCustomer,ReviseCustomerContact,Shared,SyncCustomersFromKeepinCrm}/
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

- Rules, validation, activity, KeepinCRM sync: `dotnet test tests/UnitTests/UnitTests.csproj --filter FullyQualifiedName~UnitTests.Counterparties.Customers`.
- PostgreSQL (persistence, API with alias, KeepinCRM and tax-id lookups) and the data copy from `crm`: `dotnet test tests/IntegrationTests/IntegrationTests.csproj --filter FullyQualifiedName~IntegrationTests.Counterparties` with `BREVIERP_CRM_TEST_CONNECTION` pointing at a local PostgreSQL.
- Module boundaries: `tests/ArchitectureTests/Modules/Office/CounterpartiesDependencyTests.cs`.
