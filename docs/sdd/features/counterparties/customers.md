# Clients

**Static code review:** 2026-12-19. **Module:** counterparties (moved from Crm by [CP-001](../../specs/counterparties/001-counterparties-module/README.md)).

Customer/contact master with clients from KeepinCRM. Staff with the `Counterparties` page right («Контрагенти», group «Менеджер сервісу») create, read, search/page, revise and deactivate customers and contacts. Admin-only merge keeps victim roots and audit while moving contacts and external identities to the survivor. Exact external identities are unique; similar names or shared emails never auto-merge. A Manager reads and writes owned clients. Every mutation has requestId replay and a root revision; the successful intent/result audit is stored in the same transaction (`counterparties."MutationRequests"`). There is no destructive customer/contact delete API. Clients come from KeepinCRM: the daily `keepin-clients` step and `POST /api/counterparties/customers/keepin-sync` refresh them by KeepinCRM ID ([CRM-002](../../specs/crm/002-keepincrm-clients/README.md), [runbook](../../operations/jobs/sync-job.md#keepin-clients)). Domain events reach «Журнал дій» through the module outbox. Since [CP-002](../../specs/counterparties/002-keepincrm-full-client-cards/README.md) the sync brings the whole KeepinCRM card (each contact person with their phones, notes, the KeepinCRM creation date) and keeps what was changed in Brevi; every change of a card, by staff or by the sync, writes a history line (when, who, field before and after) that the card reads from `GET …/{customerId}/history`, whose oldest line is always «Створено картку» at the card's creation date (added at read time for a card older than the history or from KeepinCRM, CP-002 R-06a); KeepinCRM's API has no read of a client's journal of notes or edit history, so only its `comment` is brought over (checked against the published API 19.12.2026); notes come from `GET …/{customerId}/notes`, and «Додати нотатку» (`POST …/{customerId}/notes`, requestId journal, the Edit action of «Контрагенти» like a new contact, access audit 2026-12-20) adds a note with the date and the author's name (19.12.2026). «Редагувати» (`PUT …/{customerId}/notes/{noteId}`) and «Видалити» (`DELETE …/{customerId}/notes/{noteId}`, the Delete action of «Контрагенти») go through the root with a requestId (правка 19.12 п.3): the note keeps its date and author and gets `EditedAt`/`EditedByName`; a deleted note is soft-deleted (`DeletedAt`, `DeletedByName`) and hidden; «Історія змін» writes `NoteChanged` (old and new text) and `NoteRemoved`; the KeepinCRM sync leaves an edited or deleted note as it is (migration `AddCustomerNoteEditing`). `ICustomerDirectory.FindLinkKeysAsync` gives other modules the card's link keys: the client and every client merged into it (ids, public ids, names), so the tabs «Завдання в цех» and «Угоди» also list records made before a merge or moved from an old system with a name or КП number only (CARD-001 R-04). `ICustomerDirectory.FindActiveByNamesAsync` answers which one active card a company name means (none when several have it), for a record that has only the name, such as an old manager task (CARD-001). Since [CP-003](../../specs/counterparties/003-customer-files/README.md) the card has «Файли»: any file up to 100 MB (at most 500 per client) goes to the Brevi CDN through Media's `ICdnStorage`; the row is a part of the `Customer` root, added and soft-deleted only through it under a row lock, with «Історія змін» lines `FileAdded` / `FileRemoved` and «Журнал дій» entries. Unlike the card itself, files are open to every staff member with the `Counterparties` right, not only the owner; upload and delete need the Edit action. A merge moves the files to the survivor. Since 21.12.2026 (CP-002 R-09, table items 61, 62) a card has its own «Вид діяльності» and «Кількість працівників» (a number or a range kept as written, «40–100»): edited with the card (`CustomerInput.profile`), shown in the card and the list, found by the list's search, and filled by the KeepinCRM sync from the client's custom fields («Кількість працівників», «Кількість робітників» and the like), each field until somebody changes it in Brevi; an empty KeepinCRM value never clears it (24.12.2026, table item 62). Since 21.12.2026 (CP-002 R-10, table item 29) a card also has «Відповідальний менеджер»: an active Manager or Admin picked from `GET /api/counterparties/customers/responsibles` (`CustomerInput.responsible`, through `ICustomerStaffLookup` over Identity's `IStaffDirectory`, `Adapters/Identity/CustomerStaffLookup.cs`), shown in the card and the list and filled by the sync from KeepinCRM's `main_responsible` (matched to the employee of the same name, else the name alone) until somebody changes it in Brevi; it does not change who may open the card (`OwnerId`). Since [CP-004](../../specs/counterparties/004-customer-legal-entities/README.md) (21.12.2026) a card has «Юридичні особи та назви»: several legal entities (name, ЄДРПОУ/ІПН, IBAN, address; the primary one repeats in the card's own requisites) and alternative names, changed only through the root with a requestId. One code belongs to one client (409 names the other card, an advisory lock orders two savers); search and lookups find the card by any name or code; Deals, Shipping and Accounting let a record name the entity and keep a copy of its name and code (`ICustomerLegalEntityDirectory`); a merge moves entities and names.

Routes: `/api/counterparties/customers...`, `/api/counterparties/customers/{customerId}/contacts...`, `/api/counterparties/customers/{customerId}/files...` (list, upload, `{fileId}/content`, delete) and `/api/counterparties/customers/{customerId}/names...` (read; `legal-entities` and `aliases`: add, change, delete). The old `/api/crm/customers...` aliases were removed in CP-001 release 2 (2026-12-16).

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
    Files/                            CustomerFile, Customer.Files.cs: add, soft delete, limit 500, merge (CP-003)
    Leads/                            Customer.Leads.cs, LeadOrigin: a card takes a lead once (LEAD-003); an existing responsible stays (D-1)
    LegalEntities/, Aliases/          CustomerLegalEntity, CustomerAlias and their root methods: primary entity, codes, limits, merge (CP-004)
    Sources/                          SourceFingerprint, SourceSyncOutcome, Customer.Sources.cs: KeepinCRM rules (R-01–R-05)
    Profile/                          CustomerProfile, EmployeeCount, CustomerResponsible value objects, Customer.Profile.cs and Customer.Responsible.cs: activity, employees and the responsible manager, their KeepinCRM sync (R-09, R-10)
  Counterparties.Application/Counterparties.Application/
    Abstractions/Customers/           transaction session, mutation store and read ports; Views/ detail records; KeepinCrm/ client source and sync store; Files/ file store, CDN storage, read port, CustomerFileView (CP-003)
    Features/Customers/
      Queries/GetCustomer/, GetCustomers/                 scoped SQL detail and page projections
      Queries/GetCustomerHistory/, GetCustomerNotes/      card tabs «Історія змін» (author names via IActivityActorNames; Specs/, origin line «Створено картку») and «Нотатки»
      Queries/GetCustomerFiles/, GetCustomerFileContent/  card tab «Файли»: projection with uploader names; bytes up to 20 MB, else a CDN redirect
      Queries/GetCustomerLookup/, GetCustomersByKeepinIds/, GetCustomersByTaxIds/, GetCustomerInternalId/, GetActiveCustomer/, GetCustomerLinkKeys/, GetCustomersByNames/   reads for other modules
      Queries/GetCustomerNames/, FindLegalEntity/          «Юридичні особи та назви»; one entity for other modules
      Commands/SaveLegalEntity/, RemoveLegalEntity/, SaveCustomerAlias/, RemoveCustomerAlias/   CP-004
      Commands/CreateCustomer/, ReviseCustomer/, SaveCustomerContact/, MergeCustomers/, AcceptLead/, AddCustomerNote/
      Commands/UploadCustomerFile/, DeleteCustomerFile/   CDN first, row second; a refused or failed save removes the CDN object
      Commands/SyncKeepinCrmClients/  KeepinCRM → Brevi client sync: Results/ (run, result, identity and source keys), Source/ (snapshots), Mapping/ (client, contacts, one card)
      Shared/                         Inputs/, Mapping/ (domain to detail), Specs/ (card access for the tabs; ExistingCustomerIdSpec for files)
    Features/Activity/EventHandlers/  CustomerActivity and SupplierActivity for «Журнал дій»
  Counterparties.Contracts/Counterparties.Contracts/Customers/   ICustomerDirectory and LegalEntities/ICustomerLegalEntityDirectory (other modules), Leads/ILeadCustomerIntake (LEAD-003: Crm finds similar cards and gives a lead to one), ICustomerUsageSource (port Crm and Shipping implement: the KeepinCRM sync hides a client a КП, an address or a shipment uses instead of deleting it)
  Counterparties.Infrastructure/Counterparties.Infrastructure/
    Contracts/Customers/              CustomerDirectory, CustomerLegalEntityDirectory, LeadCustomerIntake
    Persistence/Repositories/Customers/  read repository, write session and root locks, mutation journal (idempotency), KeepinCRM sync store
    Persistence/Repositories/CustomerTimeline/  history and notes read repositories
    Persistence/Repositories/CustomerFiles/     file store (client row lock FOR UPDATE, not deleted files only) and file read repository
    Adapters/Media/CustomerFileStorage.cs       ICustomerFileStorage over Media.Contracts ICdnStorage
    Persistence/Configurations/Customers/, CustomerNames/, CustomerTimeline/, Persistence/Migrations/  schema counterparties
    Integrations/KeepinCrm/Clients/   KeepinCRM clients source on the shared KeepinCrmPageClient (BuildingBlocks); Parsing/ (client row, contacts and their custom fields, notes, JSON helpers); the sync holds the shared KeepinCRM read lock
  Counterparties.Api/Counterparties.Api/
    Access/                           CounterpartiesAccess policy, CustomerActorClaims
    Endpoints/Customers/
      CustomersEndpoints.cs           group /api/counterparties/customers
      CustomerContactsEndpoints.cs    group …/{customerId}/contacts
      CustomerFilesEndpoints.cs       group …/{customerId}/files
      {CreateCustomer,CreateCustomerContact,DeleteCustomerFile,GetCustomer,GetCustomerFileContent,GetCustomerFiles,GetCustomerHistory,GetCustomerNotes,GetCustomers,MergeCustomers,ReviseCustomer,ReviseCustomerContact,Shared,SyncCustomersFromKeepinCrm,UploadCustomerFile}/
    Endpoints/CustomerNames/          CustomerNamesEndpoints.cs, group …/{customerId}/names; {GetCustomerNames,SaveLegalEntity,DeleteLegalEntity,SaveCustomerAlias,DeleteCustomerAlias}/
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
  Letters[Correspondence] -->|ICustomerEmailDirectory| CQRS
  Others[Production, Accounting, Deals, Telephony, Shipping] -->|ICustomerDirectory| CQRS
  CQRS -->|ICustomerFileStorage| CDN[Brevi CDN via Media ICdnStorage]
```

[API contract](../../contracts/openapi.json), [database ownership](../../architecture/data-model/counterparties.md), [local migration job](../../operations/data/crm-clients.md).

## Tests

- Rules, validation, activity, history, files, KeepinCRM card sync and parser: `dotnet test tests/UnitTests/UnitTests.csproj --filter FullyQualifiedName~UnitTests.Counterparties.Customers` (`History/`, `Files/`, `KeepinCrm/ClientSync/`, `KeepinCrm/Fields/`, `Names/`, `Profile/`).
- PostgreSQL (persistence, API, files with history and merge, KeepinCRM and tax-id lookups, `Names/`: search by any name or code, one code per client under a race, the copy of old requisites), the data copy from `crm` and the drop of the old tables: `dotnet test tests/IntegrationTests/IntegrationTests.csproj --filter FullyQualifiedName~IntegrationTests.Counterparties` with `BREVIERP_CRM_TEST_CONNECTION` pointing at a local PostgreSQL.
- Module boundaries: `tests/ArchitectureTests/Modules/Office/CounterpartiesDependencyTests.cs`.
