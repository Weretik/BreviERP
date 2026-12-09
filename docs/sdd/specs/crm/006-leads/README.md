# LEAD-001 — «Ліди»: calling the companies the AI finds

**Status:** stage 1 (backend) implemented 2026-11-08; Admin stages 2–3 in brevi-web; change «Мій день» and «Ліди» split (R-12…R-19) backend implemented 2026-12-09. **Date:** 2026-11-08, changed 2026-12-09. **Module:** Crm («Менеджер сервісу»), schema `crm`. Feature card: [leads](../../../features/crm/leads.md). Contract: [OpenAPI](../../../contracts/openapi.json).

## Why

The owner asked on 2026-11-08 (project thread «Сделать страницу «Ліди»») for a page where managers call the companies an AI writes into the Google sheet «Лиды Brevi» (25 columns: ID, date, category A/B/C, company, region, industry, signal, why 50+ units, what to offer, contacts, whom to call, call reason, …). Today managers mark calls in the sheet, which is hard to read. The owner chose, from three concepts ([canvas](https://claude.ai/artifact/V6B1tNfxWfoQbDicuB2PuM)):

- concept C «Мій день» as the main tab: today's calls in a queue, one lead large with what to say and big result buttons;
- a tab «Усі ліди» where managers take leads for themselves;
- the old sheet tabs «Сводка» and «Справочники» go to a separate page in «Адміністрування»;
- the sheet keeps being filled by the AI; Brevi syncs it every weekday morning in the daily job, and «Синхронізувати зараз» is for Director and Admin by default;
- a call with a next contact puts a task into «Мої завдання» by itself.

## Decision: inside Crm, not a new module

Leads are the start of the client work of «Менеджер сервісу» and create manager tasks, so they live in Crm next to clients, КП and tasks, and share its DbContext (one transaction for a call and its task). The sheet is read with Application Default Credentials like the purchase register of Purchasing, without a shared library: modules do not reference each other.

## Rules

- **R-01 Access.** Page `leads` («Менеджер сервісу › Ліди», view + edit): defaults Admin and Manager. Page `lead-stats` («Адміністрування › Ліди: зведення, довідники, синхронізація», view + create + edit): default Admin; create is «Синхронізувати зараз», edit is «Довідники». The director always passes. A role made on «Права доступу» is treated like a manager.
- **R-02 Sheet fields.** *The manager columns part is superseded by R-12 (2026-12-09): the sheet no longer takes leads or records calls.* Columns are found by header (Russian names of the sheet), so the AI may add or move columns; «ID» and «Предприятие» are required. A row without a whole-number ID or company is skipped. The AI may repeat an ID, so the ID is only the number managers search by (owner, 2026-11-08); a company written on several rows keeps its first row and the repeats are listed as the sync warning. The sheet owns the company fields: every sync overwrites them (long texts are cut, never refused). Dates read as `yyyy-MM-dd` or `dd.MM.yyyy`; anything else is empty. The manager columns of the sheet («Кто взял в работу», «Статус» other than «Свободно», «Результат звонка», «Следующий контакт», «Комментарий») are kept once, on the first sync, as «З таблиці» notes. Since 2026-11-08 (owner: managers already took ~960 leads in the sheet) the manager work is brought in too, each new sheet value once (`Lead.SheetOwner`, `Lead.SheetResult`), so a release or a call in Brevi is not undone by the next sync:
  - «Кто взял в работу» takes a free open lead for the active Manager whose name has the first word of the sheet name (Russian and Ukrainian spellings compared as one: «Анастасия» = «Анастасія»); no or two matching managers leave the lead free and name the value in the sync warning.
  - «Результат звонка» becomes a call of that manager on that manager's lead, with «Комментарий» as the comment; the call is dated «Дата добавления» 09:00 Kyiv (the sheet has no call date). The result is a «Довідники» result with the same name, else the default result for the Russian sheet value (by outcome when renamed): «Не дозвонились», «Вышли на ответственного» → «Вийшли на відповідального», «Узнать позже» → «Передзвонити», «Отправить предложение» / «отправили на почту» / «Нужен расчёт» / «Потенциальный заказ» → «Надіслали пропозицію», «Отказ» / «Потребности сейчас нет» → «Відмова», «Нецелевое предприятие» → «Нецільове підприємство», «ПЕРЕНЕСЕН в CRM» → «Перенесено в CRM»; a mapped value keeps «У таблиці: «…».» in the comment. «Не звонили» is no call; an unknown value is listed in the warning and applies once such a result exists.
  - «Следующий контакт» (09:00 Kyiv) is the next contact of that call and makes a «Подзвонити» task; a retry without a date gets no date (no task flood).
  - «Статус» is not used: the sheet has only «Свободно».
- **R-03 Sync.** Step `leads` of the daily brevierp-sync job (Mon–Fri 09:00 Kyiv) and «Синхронізувати зараз» run the same code. The whole sheet is read and checked first, then applied in one transaction under a PostgreSQL advisory lock: a failure changes nothing and is saved as the last error; a parallel run gets 409. Rows are matched by the company name with case, quotes and extra spaces ignored («ТОВ "Ромашка"» = «тов ромашка»), not by «ID» (owner, 2026-11-08); a renamed company becomes a new lead and the old one «немає в таблиці»; a lead whose row disappeared stays with its calls and is shown «немає в таблиці». New category codes are added to «Довідники» without a description. The tab is found by id (default gid 2104296700 of spreadsheet `1KRW3OeGi2fBTcGCdDWuww7qveGT1vbntgXt17brd2FQ`, config `Crm:LeadSheet`); the runtime service account must be a viewer of the sheet.
- **R-04 Taking.** Everyone with the page sees every lead. «Взяти собі» makes a free open lead the actor's (`New` → `InWork`); a lead somebody has is 409 with their name. «Повернути у вільні»: the owner, or Director/Admin for anybody's lead; the next contact is cleared, the open «Подзвонити» task deleted, the stage goes back to `New` (no calls) or `InWork`.
- **R-05 Stages.** `New` → `InWork` → `Talking` → `Offer` → `Client` or `Closed`. Only a recorded call changes the stage after taking. `Client` and `Closed` end the work: no taking, no calls.
- **R-06 Call results.** A result has a name (the director's text) and an outcome: `Retry` (next try in `RetryDays`, default 1, unless a date is given), `Callback`, `Talking`, `Offer` (a next contact is required), `Client`, `Closed` (no next contact). Seeded: «Не дозвонились» (retry 1 day), «Не відповідають» (retry 2 days), «Передзвонити», «Вийшли на відповідального», «Надіслали пропозицію», «Перенесено в CRM», «Відмова», «Нецільове підприємство». Results are never deleted, only switched off; at most 30.
- **R-07 Recording a call.** Only the owner records calls; a free lead is taken by the caller first. A call stores who, when, the result name and outcome, a comment (≤ 2000) and the next contact; it is never changed. The next contact may not be more than 5 minutes in the past. Every change checks the version the screen loaded (409).
- **R-08 Tasks.** Recording a call marks the lead's open «Подзвонити» task done; a next contact creates a new task for the actor: «Подзвонити: <компанія>», due at the next contact, description with the lead number, result, comment and call reason, `LeadId` set. So one open task per lead at most; the task opens the lead from «Мої завдання».
- **R-09 «Мій день».** *Superseded by R-17 for the admin: `getCrmLeadsMyDay` stays until brevi-web uses `getCrmMyDay`, then it is removed.* Own open leads due by the end of the Kyiv day or never called (overdue and today first by time, then new by category and taking time), the next 50 planned later, calls recorded today, today's plan (calls + queue) and the number of free leads.
- **R-10 «Зведення».** For a period of Kyiv dates (default the last 7 days): totals now (all, free, in work, offer, clients, closed, overdue), calls and new leads in the period; a row per manager (own open leads, calls, % reached = calls that are not retries, offers, clients, overdue); calls per result; up to 20 industries by category; the last sync.
- **R-11 «Довідники».** Call results (add, rename, outcome, retry days, on/off, order) and categories (description only; codes come from the sheet).

## Change 2026-12-09: «Мій день» and «Ліди» split

The owner decided on 2026-12-09 (project thread «Ліди: Мій день і таблиця») that «Менеджер сервісу» gets two menu items: «Мій день» (a new page: today's leads and tasks of the signed-in manager) and «Ліди» (a table like the Google sheet). A lead stays one aggregate (`Crm.Domain.Leads.Lead`); no other module gets a lead entity. All the calling work happens in the admin; the sheet is only an inlet of new companies.

- **R-12 Sheet is an inlet only.** The sync no longer reads «Кто взял в работу», «Результат звонка», «Следующий контакт» and «Комментарий» to take leads or record calls (R-02 manager-work part removed). They are still kept once as «З таблиці» notes of a new lead. The columns `SheetOwner` and `SheetResult` are no longer written; they are dropped in a later release (expand, then contract). The sync still matches rows by company name and never touches the owner, stage, calls or next contact.
- **R-13 Source.** Every lead has a source: `Sheet` (the sheet «Лиды Brevi»; every lead before this change), `KeepinCrm` (a KeepinCRM lead, R-16) or `Manual` (added in the admin, R-15). `GET /api/crm/leads?source=` filters by it. Sheet-only fields (`sourceId` — the sheet «ID», category, signal, …) are empty for other sources. A sheet row or a KeepinCRM lead whose company matches an existing lead of another source links to it: it fills only the fields that are empty and keeps the lead's source; for its own source it overwrites them.
- **R-14 Owner.** A Manager takes only a free lead for himself and gives back only his own (as R-04). Admin (the director included) assigns any open lead to any active Manager, or to himself, or frees it: `PUT /api/crm/leads/{id}/owner` with `ownerUserId` (null frees) and the loaded `version` (409 when stale). The rule is in the root (`Lead.AssignOwner`): a Manager asking for somebody else is 403 «Менеджер може взяти лід лише собі.», a taken lead is 409 with the owner's name, a finished lead is 400. A change of owner or a release deletes the lead's open «Подзвонити» task (the new owner sees the lead in «Мій день» by its next contact); the next contact is kept on a reassignment and cleared on a release. `GET /api/crm/leads/managers` lists the active Managers (`userId`, `name`) for the picker.
- **R-15 Manual lead.** «Додати лід» (`POST /api/crm/leads`, `leads` edit): `requestId`, company and phone required, e-mail, region, industry, whom to call and comment optional, `takeForMe` takes it at once. A company whose name key (R-03) already exists is refused 409 «Лід «…» уже є (№ …).» A repeat with the same `requestId` returns the first lead; the same id with other data answers 409 (idempotency rules 2). The comment is the lead's note.
- **R-16 KeepinCRM leads.** KeepinCRM keeps leads in `GET /v1/clients` with the lead flag; Brevi reads them with `q[lead_true]=true` (the client sync keeps `q[lead_false]=true`). A KeepinCRM lead is upserted by `KeepinCrmClientId` (unique): name (company, else person), phones and contact person as contacts and whom to call, the first e-mail, region (`region`, else `city`), comment (`comment`, `note`, `description`) as the note. A lead with the same company name is linked instead of a duplicate; two KeepinCRM leads with one name: the second is skipped and reported. The owner, stage and calls are never touched. It runs as the step `keepin-leads` of the daily sync job and inside «Синхронізувати зараз» after the sheet; each source has its own transaction, lock and last-run state (`keepin-leads`), so a failure of one does not stop the other. Not verified against the live API: the parser accepts `items`, `data` or a bare array and missing fields.
- **R-17 «Мій день».** Page `my-day` («Менеджер сервісу › Мій день», view + edit; defaults Admin and Manager, also for roles saved before; the director always). `GET /api/crm/my-day`: `leads` — own open leads not done today: never called or next contact before the end of the Kyiv day, overdue first, then by next contact, never called last by category and taking time; `tasks` — own open tasks (assignee = me, not done) due before the end of the Kyiv day or urgent, overdue first, then urgent, then by due time, each with `group`: `Crm` (linked to a client or a lead), `Own` (author = assignee), `FromManager` (given by somebody else); the group is computed on read. Counts: `freeLeads` (open leads without owner), `overdue` (overdue leads and tasks in the two lists), `callsToday` (own calls since the start of the Kyiv day). Reads are projections without tracking.
- **R-18 Own task.** `POST /api/crm/my-day/tasks` (`my-day` edit): title (≤ 200), due time, optional description (≤ 4000); a task with author = assignee = the signed-in user (`ManagerTask.CreateOwn`). A Manager still cannot give tasks to others (`manager-tasks`). No request key: a duplicate task is only a nuisance and the admin locks the button while it runs (idempotency rules 1).
- **R-19 Last comment and result tone.** A lead keeps `lastComment` (the comment of the latest call that had one) and `lastOutcome` (the outcome of the last result, for the colour of the table cell); both are filled for existing leads by the migration. List rows carry `source`, `owner`, `lastResultName`, `lastOutcome`, `lastComment`, `contacts`, `email`, `whomToCall`, `sourceId`.

### Design of the change

| Endpoint | Operation id | Access | Repeat | Rate limit |
| --- | --- | --- | --- | --- |
| `POST /api/crm/leads` | `createCrmLead` | `leads` edit | `requestId` + hash, unique index | global (signed-in, cheap) |
| `PUT /api/crm/leads/{id}/owner` | `assignCrmLeadOwner` | `leads` edit | sets a value with `version` (409 stale) | global |
| `GET /api/crm/leads/managers` | `getCrmLeadManagers` | `leads` view | read | global |
| `GET /api/crm/my-day` | `getCrmMyDay` | `my-day` view | read | global |
| `POST /api/crm/my-day/tasks` | `createCrmMyDayTask` | `my-day` edit | client lock (plain record) | global |
| `POST /api/crm/lead-stats/sync` | `syncCrmLeads` (changed: also KeepinCRM) | `lead-stats` create | lock, upsert | `HeavyOperation` (unchanged) |

Data: migration `SplitLeadsAndMyDay` adds to `Leads` `Source` (default `Sheet`), `KeepinCrmClientId` (unique where not null), `Note`, `LastComment`, `LastOutcome`, `RequestId` (unique where not null), `RequestHash`, and makes `SourceId` nullable; `LastComment` and `LastOutcome` are copied from the calls. The previous release keeps working: every new column is nullable or has a default; it would fail only to read a manual or KeepinCRM lead (no `SourceId`) made while it still runs. Rollback: the previous image ignores the new columns; manual and KeepinCRM leads must not be created before a rollback.

Scenarios of the change:

| ID | Given | When | Then |
| --- | --- | --- | --- |
| SC-07 | A sheet row whose «Кто взял в работу» names a manager and «Результат звонка» a result | Sync | The lead stays free with no call; the values are only in «З таблиці» notes |
| SC-08 | A free lead, a lead of Anastasiia | Vadym (Manager) assigns the free one to himself, then Anastasiia's to himself, then the free one to Anastasiia; the director assigns Anastasiia's to Vadym, then frees it | Taken; 409 with her name; 403; Vadym's with the open task deleted; free |
| SC-09 | A lead «ТОВ Ромашка» | Create «тов "ромашка"»; create «Сокіл» twice with one `requestId`; the same id with other data | 409 naming the existing lead; one lead, both 2xx; 409 idempotency conflict |
| SC-10 | KeepinCRM returns two leads, one named like a sheet lead | Import twice | One created (`KeepinCrm`), one linked (source stays `Sheet`); the second run changes nothing; a KeepinCRM failure leaves the sheet sync done |
| SC-11 | Own leads: new, overdue, due tomorrow; own tasks: own today, from the director overdue, lead call urgent next week, done | «Мій день» | Leads [overdue, new]; tasks [overdue `FromManager`, urgent `Crm`, today `Own`]; overdue 2 |
| SC-12 | A Manager | Adds an own task | Author = assignee = the Manager, group `Own` |

## Scenarios

| ID | Given | When | Then |
| --- | --- | --- | --- |
| SC-01 | Sheet with 3 rows | Sync, then the sheet changes a company and loses a row | 3 added; then 1 updated, 1 gone; the owner and work stay; categories A, B; notes from «Кто взял» |
| SC-02 | Anastasiia took lead 1 | Vadym takes it; Vadym records a call | 409 with Anastasiia's name; 403 |
| SC-03 | Own lead | «Передзвонити» without a date; «Не дозвонились»; «Передзвонити» in 3 days; «Відмова» | 400; next contact +1 day and a task; first task done, new task due in 3 days with LeadId; stage Closed, no open task |
| SC-04 | Own lead with a task | Vadym releases it; the director releases it | 403; free, task deleted |
| SC-05 | One lead due today, one in 4 days, one free | «Мій день», «Усі ліди» search «київ», free chip | queue [1], later [2], 2 calls today, plan 3, free 1; one found; free [3] |
| SC-06 | Two calls (retry, offer) | «Зведення» for the default period | 2 calls, 50 % reached, 1 offer, results listed, industry «Склад» first, sync rows 3 |

Evidence: `tests/IntegrationTests/Crm/LeadPersistenceTests.cs` (SC-01…SC-06), `tests/IntegrationTests/Crm/LeadMyDayPersistenceTests.cs` (SC-08…SC-12 over PostgreSQL), `tests/UnitTests/Crm/Leads/` (parser, domain rules, owner rules, manual and KeepinCRM leads, access defaults, contract and policies), `tests/UnitTests/Crm/MyDay/` (groups, own tasks, validators, contract).

## Data

Schema `crm`, migration `AddLeads`, see [Crm schema](../../../architecture/data-model/crm.md): `Leads`, `LeadCalls`, `LeadCallResults` (seeded), `LeadCategories`, `LeadSyncStates`, and `ManagerTasks.LeadId`. Identity users and results are stored as ids with names, without foreign keys. Rollback: the previous image ignores the new tables and column.

## Admin stages (brevi-web)

2. «Менеджер сервісу › Ліди»: tabs «Мій день» (concept C) and «Усі ліди» (list with search, chips «Мої / Вільні / Усі», category, «Взяти собі»); the lead card; the task panel of «Мої завдання» links to the lead.
3. «Адміністрування › Ліди»: tabs «Зведення» and «Довідники», «Синхронізувати зараз» with the last sync.
