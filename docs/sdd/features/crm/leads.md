# «Менеджер сервісу»: leads and «Мій день»

**Implemented:** backend of [LEAD-001](../../specs/crm/006-leads/README.md) (2026-11-08) and its change «Мій день» and «Ліди» split, R-12…R-19 (2026-12-09). A lead is one aggregate whatever its source: the AI sheet «Лиды Brevi» (`Sheet`), KeepinCRM leads (`KeepinCrm`) or «Додати лід» in the admin (`Manual`). The sheet is only an inlet of new companies: the step `leads` of the daily sync job and «Синхронізувати зараз» bring rows in by company name without touching the calling work, and the sheet manager columns no longer take leads or record calls. The step `keepin-leads` and the second half of «Синхронізувати зараз» upsert KeepinCRM leads by their KeepinCRM id and link a lead with the same company. On the «Ліди» table a Manager takes a free lead for himself and gives back his own; Admin and the director give any lead to any manager. «Мій день» shows the signed-in user's leads to call today and tasks for today (grouped `FromManager`, `Crm`, `Own`) and adds own tasks; `?date=` shows another day, with overdue tasks apart (R-20). A task about a lead can be given without a call; it is an ordinary [manager task](manager-tasks.md) and later calls or a new owner do not touch it. A recorded call keeps the last result, its outcome and the last comment; a next contact makes a «Подзвонити» task in «Мої завдання» (on the client card too when exactly one card has the company name, see [manager tasks](manager-tasks.md)) and closes the previous one. «Адміністрування › Ліди» shows «Зведення» with the last run of both sources, edits «Довідники» and runs the sync.

**A lead becomes a client** ([LEAD-003](../../specs/crm/010-lead-to-client/README.md), 2026-12-30): `POST /api/crm/leads/{id}/convert` gives any lead, once, to a chosen client card or to a new one. `GET …/client-matches` shows the cards that may already be this company (KeepinCRM, ЄДРПОУ, phone, e-mail, name); a sure match forbids a new card, a similar one needs `confirmNew`. The lead keeps its manager, calls and tasks, gets stage `Client` and a link (`ConvertedCustomerId`, `ConvertedCustomerPublicId`, name, date, who), leaves «Мої» and «Мій день» and cannot be given or released. The client card shows such leads (`GET /api/crm/leads/by-customer/{customerId}`) and their tasks (the task filter by client), also after a merge. The call result «Перенесено в CRM» only closes a lead: `Client` without a link is that old mark. Temporary decisions waiting for the client: D-1…D-3 of the specification.

Access: page `my-day` (view, edit = own task) — Admin, Manager, also roles saved before it existed; page `leads` (view, edit) — Admin, Manager; page `lead-stats` (view, create = sync, edit = references) — Admin; the director always.

## Code structure

```text
src/Modules/Crm/
  Crm.Domain/Crm.Domain/Leads/
    Lead.cs                        root (partial): calling work — take, AssignOwner, release, record call, stage, version
    Conversion/                    LEAD-003: Lead.Conversion.cs (once, keeps the manager), LeadCustomer (link), LeadContacts (phones
                                   and e-mails from the free text)
    Sources/Lead.Sheet.cs          Create from a sheet row, ApplySheet, KeyOf, MarkGoneFromSheet
    Sources/Lead.Keepin.cs         CreateFromKeepin, ApplyKeepin (link by KeepinCRM id or company)
    Sources/Lead.Manual.cs         CreateManual («Додати лід»)
    LeadCall.cs, LeadCallResult.cs, LeadCategory.cs, LeadSyncState.cs, LeadLimits.cs
    ValueObjects/                  LeadSheetRow, LeadKeepinCard, LeadManualDraft, LeadPerson
    Enums/                         LeadSource, LeadStage, LeadOutcome (stage/date rules)
    Errors/LeadErrors.cs, Events/  typed errors; LeadCreated, LeadTaken, LeadOwnerAssigned, LeadReleased, LeadCallRecorded, LeadConverted
  Crm.Domain/Crm.Domain/Tasks/ManagerTask.cs   LeadId, ForLeadCall, CreateOwn
  Crm.Application/Crm.Application/Abstractions/Leads/   ILeadStore (sync lock, row lock of one lead), ILeadSheetReader, IKeepinCrmLeadSource
  Crm.Application/Crm.Application/Abstractions/Customers/Leads/   ILeadClients: matches, accept, current card (port to Counterparties)
  Crm.Application/Crm.Application/Features/Leads/
    Queries/                       GetLeads (source filter) GetLead GetLeadManagers GetLeadsMyDay (old, until the admin uses GetMyDay)
                                   GetLeadCallResults GetLeadStats GetLeadCategories GetLeadClientMatches GetCustomerLeads
    Commands/                      CreateLead ConvertLead AssignLeadOwner TakeLead ReleaseLead RecordLeadCall SaveLeadCallResult
                                   SaveLeadCategory SyncLeads (sheet and/or KeepinCRM)
    Shared/Sync/                   LeadSheetParser (columns by header), LeadSheetSync, LeadKeepinImport
    Shared/Access/                 LeadActor, Ukrainian messages
    Shared/Converting/             LeadResponsible (who is responsible), LeadClientLinks (the card after a merge)
    Shared/Persistence/, Calling/, Mapping/   load/save helpers, card loader, «Подзвонити» task, projections
    Queries/{GetLeadEmails,GetLeadsByEmails,GetCustomerLeadEmails}/, Shared/Emails/
                                   e-mails inside a lead's texts for «Листування» (Crm.Contracts ILeadEmailDirectory, MAIL-001)
    Shared/                        LeadResponses, LeadStatsResponses (sync and stats), LeadClientResponses, LeadInputs, LeadClock (Kyiv day)
  Crm.Application/Crm.Application/Features/MyDay/
    Queries/GetMyDay/              «Мій день» read model, MyDayTaskReader (tasks of the day and overdue), MyDayTaskGroup (computed group)
    Commands/CreateOwnTask/        own task (author = assignee)
  Crm.Infrastructure/Crm.Infrastructure/
    Integrations/GoogleSheets/     GoogleLeadSheetReader (ADC, read-only), LeadSheetOptions (Crm:LeadSheet)
    Integrations/KeepinCrm/        KeepinCrmLeadHttpSource (q[lead_true]=true) on the shared KeepinCrmPageClient (BuildingBlocks),
                                   KeepinCrmLeadParser, KeepinCrmLeadOptions (shared KeepinCrm section); the run holds the shared KeepinCRM read lock
    Persistence/Configurations/Leads/               five tables, seeded call results
    Persistence/CrmDbContext.cs    implements ILeadStore
    Adapters/Counterparties/       LeadClients (over ILeadCustomerIntake), LeadCustomerUsage (the client sync keeps these cards)
  Crm.Api/Crm.Api/Endpoints/Leads/
    LeadsEndpoints.cs              /api/crm/leads (table, card, create, owner, managers, take, release, calls, client-matches, convert, by-customer)
    LeadStatsEndpoints.cs          /api/crm/lead-stats
  Crm.Api/Crm.Api/Endpoints/MyDay/MyDayEndpoints.cs   /api/crm/my-day
src/Bootstrapper/Host.Seed/Jobs/Tasks/Office/LeadsTaskRunner.cs        task `leads`
src/Bootstrapper/Host.Seed/Jobs/Tasks/Keepin/KeepinLeadsTaskRunner.cs  task `keepin-leads`
```

[API contract](../../contracts/openapi.json), [database ownership](../../architecture/data-model/crm.md), [sync job](../../operations/jobs/sync-job.md#leads).

## Tests

- `dotnet test tests/UnitTests/UnitTests.csproj --filter "FullyQualifiedName~UnitTests.Crm.Leads|FullyQualifiedName~UnitTests.Crm.MyDay"` — parser, KeepinCRM parser, sources, owner rules, validators, task groups, own tasks, access defaults, contract, policies, conversion rules and contacts (`Leads/Conversion/`).
- `dotnet test tests/IntegrationTests/IntegrationTests.csproj --filter "LeadPersistenceTests|LeadMyDayPersistenceTests|LeadConversionPersistenceTests"` — sync, taking and assigning, calls and tasks, manual leads with a request key, KeepinCRM import, «Мій день», conversion (repeat, race, matches, merge), stats over PostgreSQL (`BREVIERP_CRM_TEST_CONNECTION`).
