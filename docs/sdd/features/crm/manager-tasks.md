# «Менеджер сервісу»: manager tasks

**Implemented:** backend of [TSK-001](../../specs/crm/004-manager-tasks/README.md) (2026-11-04). Whoever has «Завдання менеджерам» (`manager-tasks`, Director and Admin by default; [ACC-002](../../specs/identity/002-access-rights/README.md) R-01) gives tasks to managers, edits, reassigns, marks urgent and deletes them, and sees every manager's tasks and workload (open, overdue, urgent, in progress, done in 7 days, % on time in 30 days). With «Мої завдання» (`tasks`) alone a person sees only own tasks, changes their status (`New`, `InProgress`, `Done`) and ticks steps. Lanes for the kanban are computed: overdue, urgent, active, done. The board shows every open task and the tasks done in a chosen period (default this Kyiv week), newest added first. Every change checks the loaded version and is written to the task history.

«Мій день» ([LEAD-001](../../specs/crm/006-leads/README.md) R-17, R-18, page `my-day`): `POST /api/crm/my-day/tasks` creates an own task (author = assignee = the signed-in user, `ManagerTask.CreateOwn`), and `GET /api/crm/my-day` lists the user's open tasks due today or urgent with a computed group (`FromManager`, `Crm`, `Own`); see [leads](leads.md).

Client card ([CARD-001](../../specs/crm/008-counterparty-cards/README.md)): `GET /api/crm/tasks?customerPublicId=&from=&to=&filter=All` lists open and done tasks of one client created in a Kyiv-day period.

## Code structure

```text
src/Modules/Crm/
  Crm.Domain/Crm.Domain/Tasks/
    ManagerTask.cs                 root: draft, own task, edit, status, urgency, steps, lane, number, history
    Errors/ManagerTaskErrors.cs    typed errors of an own task
    ManagerTaskStep.cs, ManagerTaskEvent.cs, ManagerTaskDraft.cs, ManagerTaskPerson.cs
    ManagerTaskStatus.cs, ManagerTaskLane.cs, ManagerTaskEventKind.cs
    ManagerTaskLimits.cs
  Crm.Application/Crm.Application/Abstractions/Tasks/   ITaskStore, ITaskStaffReader (assignees, Manager role; Crm.Infrastructure/Adapters/Identity)
  Crm.Application/Crm.Application/Features/Tasks/
    Commands/                      CreateTask EditTask ChangeTaskStatus SetTaskUrgent MarkTaskStep DeleteTask
    Queries/                       GetTasks GetTaskBoard GetTaskOverview GetTask GetTaskAssignees
    Shared/Access/                 TaskActor (`access:manager-tasks:view` sees all), Ukrainian messages
    Shared/Persistence/            load/visible/save helpers
    Shared/Building/TaskDraftResolver.cs  side panel → domain draft (assignee, client)
    Shared/                        responses, Mapping/, Validation/
  Crm.Infrastructure/Crm.Infrastructure/Persistence/
    Tasks/                         three tables, cascade steps and events
    CrmDbContext.cs                implements ITaskStore
  Crm.Api/Crm.Api/Endpoints/Tasks/
    ManagerTasksEndpoints.cs       /api/crm/tasks
    <UseCase>/                     endpoint and its request (status, urgent, step)
src/Modules/Crm/Crm.Infrastructure/Crm.Infrastructure/Adapters/Identity/TaskStaffReader.cs   Identity.Contracts adapter
```

[API contract](../../contracts/openapi.json), [database ownership](../../architecture/data-model/crm.md).

## Tests

- `dotnet test tests/UnitTests/UnitTests.csproj --filter "FullyQualifiedName~UnitTests.Crm.Tasks"` — lanes, statuses, validators, contract.
- `dotnet test tests/IntegrationTests/IntegrationTests.csproj --filter ManagerTaskPersistenceTests` — handlers over PostgreSQL (`BREVIERP_CRM_TEST_CONNECTION`).
