# «Менеджер сервісу»: manager tasks

**Implemented:** backend of [TSK-001](../../specs/crm/004-manager-tasks/README.md) (2026-11-04). Whoever has «Завдання менеджерам» (`manager-tasks`, Director and Admin by default; [ACC-002](../../specs/identity/002-access-rights/README.md) R-01) gives tasks to managers, edits, reassigns, marks urgent and deletes them, and sees every manager's tasks and workload (open, overdue, urgent, in progress, done in 7 days, % on time in 30 days). With «Мої завдання» (`tasks`) alone a person sees only own tasks, changes their status (`New`, `InProgress`, `Done`) and ticks steps. Lanes for the kanban are computed: overdue, urgent, active, done. The board shows every open task and the tasks done in a chosen period (default this Kyiv week), newest added first. Every change checks the loaded version and is written to the task history.

«Мій день» ([LEAD-001](../../specs/crm/006-leads/README.md) R-17, R-18, page `my-day`): `POST /api/crm/my-day/tasks` creates an own task (author = assignee = the signed-in user, `ManagerTask.CreateOwn`), and `GET /api/crm/my-day` lists the user's open tasks due today or urgent with a computed group (`FromManager`, `Crm`, `Own`), or with `?date=` every own task of that Kyiv day, done ones too, and overdue ones apart; see [leads](leads.md).

An edit (`PUT /api/crm/tasks/{id}`) checks the Manager role only of a new assignee: an own task of a director or administrator and a task of a manager blocked since keep their assignee, so text and due time can still be saved (правка 74).

A task may be about a lead (правка 74): `leadId` in the create and edit bodies (an edit without it keeps the lead, `clearLead` removes it), filter `GET /api/crm/tasks?leadId=`, and `leadCompany` in every answer. `IsLeadCall` marks only the «Подзвонити» task a recorded call made; calls and owner changes close or delete only that one. The filter by client also returns the tasks of leads that became this client (LEAD-003 R-09); the tasks themselves are not changed.

«Оновити з KeepinCRM» ([TSK-002](../../specs/crm/009-keepincrm-tasks/README.md), `POST /api/crm/tasks/keepincrm-import`, page `manager-tasks` action Edit, Admin by default, rate limit `HeavyOperation`): reads every KeepinCRM task and upserts open tasks and tasks completed in the last 90 days by `KeepinCrmTaskId` in one save under an advisory lock. The KeepinCRM client links the task to a client of «Клієнти», else to a lead; the responsible and creator are matched to managers by e-mail, then name, else they are whoever pressed the button. A task changed in Brevi since its import (`Version` ≠ `KeepinCrmSyncedVersion`) is never overwritten. Rows and the card carry `isFromKeepinCrm`. 409 while another import runs, 503 when KeepinCRM cannot be read (nothing changes).

Client card ([CARD-001](../../specs/crm/008-counterparty-cards/README.md)): `GET /api/crm/tasks?customerPublicId=&from=&to=&filter=All` lists open and done tasks of one client created in a Kyiv-day period, also those of clients merged into the card (`ICrmCustomerReader.FindLinkedPublicIdsAsync`). From the card (правка 19.12 п.54) a person with «Мій день» Edit gives himself a task about the client (`POST /api/crm/my-day/tasks` with `customerPublicId`) and changes it (`PUT /api/crm/my-day/tasks/{id}`, `ManagerTask.EditOwn`: only a task whose author and assignee are the signed-in user; title, description, due time and client, while urgency, steps and status stay; a task given by somebody else is 403, a stale version 409).

Old tasks without a client (правка 54): a task shows on a card only when it stores the client. At every deploy, after the migrations, `TaskCustomerLinkSeeder` sends `LinkTasksToCustomersCommand`, which links each task without a client to the one active client card that has its company name: the lead's company for a lead's task, else the whole title or its part after «:» («Подзвонити: ТОВ „…“»). Quotes, punctuation, case and the place of the legal form are ignored; display, legal, legal entity and alternative names count, merged clients lead to the card that absorbed them, and two different legal forms are two companies. No match, several cards or an archived card leave the task as it is; the deploy log lists such task ids. No copy is made: `ManagerTask.LinkCustomer` adds the history line `CustomerLinked` and a task is never linked twice this way, so a client removed by hand stays removed. A linked task still follows KeepinCRM, which cannot take the link away. A new «Подзвонити» task of a lead call takes the client the same way when it is created.

## Code structure

```text
src/Modules/Crm/
  Crm.Domain/Crm.Domain/Tasks/
    ManagerTask.cs                 root: draft, own task and its edit, edit, status, urgency, steps, lane, number, history
    Errors/ManagerTaskErrors.cs    typed errors of an own task
    ManagerTaskStep.cs, ManagerTaskEvent.cs, ManagerTaskDraft.cs, ManagerTaskPerson.cs
    ManagerTaskStatus.cs, ManagerTaskLane.cs, ManagerTaskEventKind.cs
    ManagerTaskLimits.cs
    KeepinCrm/                     TSK-002: KeepinCrmTaskId, synced version, import and refresh
  Crm.Application/Crm.Application/Abstractions/Tasks/   ITaskStore, ITaskStaffReader (assignees, Manager role; Crm.Infrastructure/Adapters/Identity)
    KeepinCrm/                     TSK-002 ports: task source, client links, lead links (lock: shared IKeepinCrmReadLock)
  Crm.Application/Crm.Application/Features/Tasks/
    Commands/                      CreateTask EditTask ChangeTaskStatus SetTaskUrgent MarkTaskStep DeleteTask
                                   ImportTasksFromKeepinCrm (+ Source/: records, mapper, staff matcher; TSK-002)
                                   LinkTasksToCustomers (at deploy, правка 54)
    Queries/                       GetTasks GetTaskBoard GetTaskOverview GetTask GetTaskAssignees
    Shared/Access/                 TaskActor (`access:manager-tasks:view` sees all), Ukrainian messages
    Shared/Persistence/            load/visible/save helpers
    Shared/Building/TaskDraftResolver.cs  side panel → domain draft (assignee, client)
    Shared/Building/TaskLeadLookup.cs     the lead a task is about
    Shared/                        responses, Mapping/, Validation/
  Crm.Infrastructure/Crm.Infrastructure/Persistence/
    Tasks/                         three tables, cascade steps and events
    CrmDbContext.cs                implements ITaskStore
    Seeding/Tasks/                 TaskCustomerLinkSeeder (правка 54)
  Crm.Infrastructure/Crm.Infrastructure/Integrations/KeepinCrm/Tasks/   TSK-002: GET /tasks source on the shared KeepinCrmPageClient, parser, options
  Crm.Infrastructure/Crm.Infrastructure/Adapters/Counterparties/KeepinCrmTaskCustomerLinks.cs   TSK-002: KeepinCRM client id → client (ICustomerDirectory)
  Crm.Infrastructure/Crm.Infrastructure/Persistence/Repositories/KeepinCrmTaskLeadLinks.cs      TSK-002: KeepinCRM client id → lead
  Crm.Api/Crm.Api/Endpoints/Tasks/
    ManagerTasksEndpoints.cs       /api/crm/tasks
    <UseCase>/                     endpoint and its request (status, urgent, step)
src/Modules/Crm/Crm.Infrastructure/Crm.Infrastructure/Adapters/Identity/TaskStaffReader.cs   Identity.Contracts adapter
```

[API contract](../../contracts/openapi.json), [database ownership](../../architecture/data-model/crm.md).

## Tests

- `dotnet test tests/IntegrationTests/IntegrationTests.csproj --filter "FullyQualifiedName~TaskCustomerLink|FullyQualifiedName~CustomerNamesLookup"` and `tests/UnitTests --filter CompanyNameKeyTests` — old tasks linked to clients.
- `dotnet test tests/UnitTests/UnitTests.csproj --filter "FullyQualifiedName~UnitTests.Crm.Tasks"` — lanes, statuses, validators, contract.
- `dotnet test tests/IntegrationTests/IntegrationTests.csproj --filter ManagerTaskPersistenceTests` — handlers over PostgreSQL (`BREVIERP_CRM_TEST_CONNECTION`).
- `dotnet test tests/UnitTests/UnitTests.csproj --filter "FullyQualifiedName~UnitTests.Crm.Tasks.KeepinCrm"` and `tests/IntegrationTests --filter KeepinCrmTaskImportPersistenceTests` — KeepinCRM import (TSK-002).
