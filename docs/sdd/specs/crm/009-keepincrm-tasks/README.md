# TSK-002 — KeepinCRM tasks in the common Brevi task list

**Status:** backend implemented 2026-12-09 (branch `feat/keepincrm-tasks-import`). **Date:** 2026-12-09. **Module:** Crm (manager tasks, [TSK-001](../004-manager-tasks/README.md)). **Owner decision:** 2026-12-09, plan accepted. **Frontend:** brevi-web «Завдання менеджерам», same branch name.

## Why

Brevi is leaving KeepinCRM. Managers still keep their calls and reminders there as KeepinCRM tasks. They need them in Brevi, in the same list and «Мій день» as the tasks the director gives, so they can switch off KeepinCRM without losing work.

## Decisions

- **D1 Ordinary tasks.** A KeepinCRM task becomes a normal `ManagerTask`: the same list, board, card, history and «Мій день» (a task with a client or a lead is in the «CRM» group). The aggregate only gains `KeepinCrmTaskId` (unique where not null) and `KeepinCrmSyncedVersion`, the factory `ImportFromKeepinCrm` and `RefreshFromKeepinCrm`.
- **D2 Brevi wins after a change.** `KeepinCrmSyncedVersion` is the task's `Version` right after the last import. Any change in Brevi (status, step, edit, urgency) raises `Version`, so a differing value means «changed in Brevi»: later imports leave the task alone and count it in `changedInBrevi`. A refresh that applies raises `Version` too (the race guard of TSK-001 R-12) and stores the new value.
- **D3 Scope.** Every open task and the tasks completed in the last 90 days. KeepinCRM documents no date filter for `/tasks`, so the import reads every page and filters in Brevi; older completed tasks are counted in `oldCompletedSkipped`. A task deleted in KeepinCRM stays in Brevi.
- **D4 Temporary import.** Everything KeepinCRM-specific lives in `Tasks/KeepinCrm/` (domain partial and card), `Abstractions/Tasks/KeepinCrm/` (ports), `Features/Tasks/Commands/ImportTasksFromKeepinCrm/`, `Integrations/KeepinCrm/Tasks/` and the endpoint folder, so it is removed in one change; the tasks and their two columns stay.
- **D5 No «Журнал дій» entry per imported task.** The first import may add hundreds of tasks; one activity entry each would bury the journal. An imported task gets its own «Створено» history row (author = matched creator); a refresh adds an «Змінено» row with details `KeepinCRM` by whoever pressed the button. Neither raises `ManagerTaskRecorded`.
- **D6 Same KeepinCRM settings.** Section `KeepinCrm` (`KeepinCrm__ApiKey`, `BaseUrl`, `RequestsPerMinute`) like the client sync and the deal import. No new secret; the key is never logged or shown.
- **D7 One KeepinCRM reader for every module.** The GET of a page, the `X-Auth-Token` header, the pace, the 429 retry and the Ukrainian failure texts live once in `BuildingBlocks.Infrastructure/KeepinCrm/KeepinCrmPageClient` (options `KeepinCrmConnectionOptions`); the deal, task, lead, client and supplier readers keep only their paging loop and parser. KeepinCRM allows 100 requests a minute per key, shared by all of them, so every KeepinCRM import and sync holds one PostgreSQL session advisory lock (`KeepinCrmReadLock`, key 681025201, port `IKeepinCrmReadLock` in `BuildingBlocks.Application/KeepinCrm/`) on its own connection from the first page to the save: one run reads at a time across modules and Cloud Run instances, at most 80 requests a minute, and a second run answers 409 «Інший обмін з KeepinCRM … уже виконується…». Deleted with the imports once KeepinCRM is switched off.

## Rules

- **R-01 Read.** `GET {BaseUrl}tasks?page=N` with header `X-Auth-Token`, 25 a page, pages 1…`pagination.total_pages`, at most 80 requests a minute (`KeepinCrm:RequestsPerMinute`, shared page client, D7; KeepinCRM allows 100 per key), one wait and retry on 429, a safety stop at `TaskMaxPages` (1000). Every page is read before anything is written.
- **R-02 Map.** Tolerant: every field but the id may be missing or `null`, numbers and flags may be text, the list may be `items`, `tasks`, `data` or a root array. Title → title (missing: «Завдання KeepinCRM #id», cut to 200); description → `comment`, then a line «Угода: <agreement title>» when the task has an agreement (cut to 4000); `important` → «Терміново»; due → `deadline_at`, else `created_at`, else now; `completed_at` set → `Done` with that `CompletedAt`, else `New`. A task listed twice is one task (the last row wins).
- **R-03 Link.** `client.id` (clients and leads share one id space in KeepinCRM) → a client of «Контрагенти › Клієнти» through `Counterparties.Contracts` `ICustomerDirectory.FindByKeepinIdsAsync` (archived clients too, merged ones never); if none, → the lead with that `Lead.KeepinCrmClientId`; else no link. Both lookups are batched for the whole import.
- **R-04 People.** `main_responsible` → the assignee among active managers (`ITaskStaffReader.ListAssigneesAsync`, the list «Завдання менеджерам» offers): by e-mail, then by full name, ignoring case and extra spaces; a name two managers share matches nobody. Not found → whoever pressed the button, counted in `assigneeNotFound`. `creator` → the author, matched the same way, else whoever pressed the button.
- **R-05 Refresh.** A task imported earlier and not changed in Brevi (D2) takes the new snapshot; nothing different → nothing written, `Version` and `UpdatedAt` stay (`unchanged`). The author is never changed.
- **R-06 One KeepinCRM run at a time, all or nothing.** The shared KeepinCRM read lock (D7, key 681025201) is held from the first page to the save; a second task import, or a deal, lead, client or supplier run while it holds the lock, answers 409 «Інший обмін з KeepinCRM … уже виконується…» before calling KeepinCRM. KeepinCRM unreachable, a bad answer, no key or too many pages → 503 with a Ukrainian reason ending «Дані в Brevi не змінено.», nothing written. Everything else is one `SaveChanges`; a concurrent change of a task or a racing insert → 409 «Завдання змінилися під час імпорту…».
- **R-07 Result.** `{ received, added, updated, unchanged, changedInBrevi, oldCompletedSkipped, assigneeNotFound, linkedToCustomer, linkedToLead, skipped }`. `received` counts every distinct KeepinCRM task; `assigneeNotFound` and the two link counts count the imported tasks in scope (R-02, D3). `skipped` lists the KeepinCRM tasks Brevi refused (`ImportFromKeepinCrm` or `RefreshFromKeepinCrm` failed), each «#id: reason», like the deal import; they are not written and the rest is still saved.
- **R-08 Marker.** Task rows and the card carry `isFromKeepinCrm` so the admin can show a small «KeepinCRM» mark.
- **R-09 Access.** Page `manager-tasks` («Завдання менеджерам»), action Edit, now labelled «Змінювати завдання, «Терміново» і оновлювати з KeepinCRM». Defaults unchanged: Admin all, the Director always passes, Manager nothing. A role made on «Права доступу» with that action may import.

## Scenarios

- **SC-01** First import: open tasks become `New`, recently completed ones `Done`; a client task is linked to «Клієнти», a lead task to the lead; the deal is in the description; matched managers get their tasks; the rest go to the importer.
- **SC-02** Repeat without changes: `added 0, updated 0`, every task `unchanged`, nothing written.
- **SC-03** A task changed in KeepinCRM: `updated`; the same task moved to «В роботі» in Brevi first: `changedInBrevi`, Brevi values kept.
- **SC-04** A task completed 120 days ago: not imported, `oldCompletedSkipped 1`.
- **SC-05** KeepinCRM answers 500, times out, or the key is missing: 503, nothing changed, the key is not in the message.
- **SC-06** Second «Оновити» while one runs, or while a deal, lead, client or supplier run holds the shared lock: 409 without calling KeepinCRM.
- **SC-08** A KeepinCRM task Brevi refuses (no due time): listed in `skipped` with its id and reason, the rest saved.
- **SC-07** A Manager presses «Оновити з KeepinCRM»: 403.

## HTTP

| Method, route | operationId | Access | Body / answer |
| --- | --- | --- | --- |
| POST `/api/crm/tasks/keepincrm-import` | `importManagerTasksFromKeepinCrm` | `access:manager-tasks`, action edit | `ImportTasksFromKeepinCrmResponse` (R-07); 409, 503 (R-06) |

`TaskSummaryResponse` and `TaskDetailResponse` gain `isFromKeepinCrm` (R-08). Validator `ImportTasksFromKeepinCrmValidator`: the signed-in user id is positive («Не вдалося визначити користувача.»). The command has no body.

**Rate limit decision:** an import/sync endpoint, so policy `HeavyOperation` (`RequireRateLimiting`) ([rate limit rules](../../../standards/rate-limit-rules.md)).

**Idempotency decision:** an upsert keyed by the KeepinCRM task id under a partial unique index: a repeat or a retry adds nothing and writes only changed tasks (R-05). Two imports are serialized by the advisory lock (R-06); a racing copy that gets past it is caught by the unique index or `Version` and answers 409, never 500. No `requestId`: it creates no money, stock, numbered document or outside message ([idempotency rules](../../../standards/idempotency-rules.md)).

## Data

Migration `20261209161322_AddKeepinCrmTaskIdToManagerTasks` on `crm."ManagerTasks"`: `KeepinCrmTaskId bigint null` with unique index `IX_ManagerTasks_KeepinCrmTaskId` where not null, `KeepinCrmSyncedVersion integer null`. Additive and nullable, so the previous release keeps working; it runs in the Host.Seed step before the API. Rollback: revert the code; the columns stay and are ignored, or the migration's `Down` drops them.

## Design

| Layer | Path (under `src/Modules/Crm/`) | Responsibility |
| --- | --- | --- |
| Domain | `Crm.Domain/Tasks/KeepinCrm/` (`ManagerTask.KeepinCrm.cs`, `ManagerTaskKeepinCard.cs`, `KeepinCrmRefreshOutcome.cs`, `KeepinCrmTaskId.cs`: a `readonly record struct` mapped by `AddTypedIds`, still `bigint`) | import, refresh and the changed-in-Brevi guard (R-02, R-05, D2) |
| Application | `Abstractions/Tasks/KeepinCrm/` | ports: source, client links, lead links (the lock is the shared `IKeepinCrmReadLock`, D7) |
| Application | `Features/Tasks/Commands/ImportTasksFromKeepinCrm/` (+ `Source/`: records, mapper, staff matcher) | R-01–R-07 |
| Infrastructure | `Integrations/KeepinCrm/Tasks/` | source on the shared page client, parser, options |
| Infrastructure | `Adapters/Counterparties/KeepinCrmTaskCustomerLinks.cs` | client links through `Counterparties.Contracts` `ICustomerDirectory` (R-03) |
| Infrastructure | `Persistence/Repositories/KeepinCrmTaskLeadLinks.cs` | lead links: a batched no-tracking read of `Leads` by `KeepinCrmClientId` (R-03) |
| BuildingBlocks | `BuildingBlocks.Infrastructure/KeepinCrm/`, `BuildingBlocks.Application/KeepinCrm/` | shared page client, options, read lock and its port (D7) |
| Api | `Endpoints/Tasks/ImportCrmTasksFromKeepinCrm/` | HTTP (R-09) |
| Identity | `AccessCatalog` label of `manager-tasks` Edit | R-09 |

## Tasks and evidence

- **TS-01** Domain: `ManagerTaskKeepinCrmTests` (open and done, client over lead, refusal, unchanged, refresh, changed in Brevi).
- **TS-02** Source: `KeepinCrmTaskParserTests` (documented example, `tasks` key, nulls, text numbers and flags), `KeepinCrmTaskHttpSourceTests` (paging and header, no key, failed page, page guard), `KeepinCrmPageClientTests` (shared: header, no key, error status, network and JSON failure without the key, one 429 retry, pace), `KeepinCrmCounterpartySyncLockTests` (client and supplier syncs refused under the shared lock).
- **TS-03** Import: `ImportTasksFromKeepinCrmHandlerTests` SC-01–SC-06, SC-08 plus duplicate rows, unknown user and the validator; `KeepinCrmTaskMapperTests` (due fallback, cuts, deal line, people matching).
- **TS-04** Contract and access: `ManagerTaskContractTests` SC-07; endpoint snapshot; `openapi.json`.
- **TS-05** PostgreSQL: `KeepinCrmTaskImportPersistenceTests` (migration, links to a client and a lead, idempotent repeat, unique index, shared advisory lock), `DealsPersistenceTests` (the same shared lock).
- **Evidence 2026-12-09, audit fixes** (shared KeepinCRM page client and read lock, links split, `skipped`, `KeepinCrmTaskId`): `dotnet test tests/UnitTests` 1626 passed; `tests/ArchitectureTests` 148 passed; `tests/HostApiTests` 82 passed; `tests/IntegrationTests` with `KeepinCrmTaskImportPersistenceTests`, `DealsPersistenceTests`, `LeadMyDayPersistenceTests`, `ManagerTaskPersistenceTests`, `ServiceProviderValidation` and `ModuleDataIsolation` 24 passed on a local PostgreSQL 16 (the model still matches the unchanged migration).
- **Evidence 2026-12-09** (rebased on `cc7670b1`, Counterparties module): `dotnet test tests/UnitTests --filter UnitTests.Crm` 287 passed; `tests/ArchitectureTests` 148 passed; `tests/HostApiTests` 82 passed; `tests/IntegrationTests --filter IntegrationTests.Crm` 69 passed on a local PostgreSQL 16. Not checked against the live KeepinCRM API (no key in the development environment): field names follow its documentation and are read tolerantly (R-02).

## Open

- **Volume (not measured).** No live key in development, so the task count is unknown. Expected limits at 25 tasks a page and 80 requests a minute: about 4 000 tasks (160 pages, 2 minutes) fit the 2-minute exception for a staff-started operation ([quality targets](../../../architecture/overview/quality-targets.md)); about 10 000 tasks (400 pages, 5 minutes) reach the 5-minute Cloud Run request timeout. The first real run's result line gives the counts (`received`, `oldCompletedSkipped`); if KeepinCRM holds more than about 4 000 tasks, move the import to a «Фонові задачі» step next to `keepin-leads`.
- If KeepinCRM confirms a completed-date filter for `/tasks`, add it to the URL to read fewer pages; the Brevi filter stays.
