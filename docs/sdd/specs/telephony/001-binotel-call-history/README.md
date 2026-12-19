# TEL-001 — «Дзвінки»: Binotel call history in the client card

**Status:** implemented 2026-12-13 (branch `feat/binotel-call-history`), not yet connected to a live Binotel account (no key in development). **Date:** 2026-12-13. **Module:** Telephony (new, schema `telephony`, [ADR-0025](../../../architecture/decisions/0025-telephony-module.md)). **Owner decision:** 2026-12-13, client correction 45 item 2 («історія дзвінків у картці клієнта, за весь період»), owner asked for the full cycle. **Frontend:** brevi-web, tab «Дзвінки» of the client card and page «Адміністрування → Телефонія Binotel», same branch name.

## Why

Brevi's managers talk to clients through Binotel (Ukrainian cloud PBX). Today the call history lives only in the Binotel cabinet, so a manager who opens a client in Brevi does not see who called whom, which calls were missed and what was said. The client asked for the history of incoming, outgoing and missed calls in the client card, with date, time, number, manager, result and a link to the recording, for the whole period, with new calls coming in by themselves.

## Decisions

- **D1 Own module.** Calls are a new module Telephony with schema `telephony`, not part of Crm or Counterparties: they come from an outside system with its own pace and failures, are written by a webhook and a background task, and grow independently of clients (a call may belong to no client yet). It reads client phones through `Counterparties.Contracts` and staff names through `Identity.Contracts`; nobody reads Telephony yet, so `Telephony.Contracts` is empty ([ADR-0025](../../../architecture/decisions/0025-telephony-module.md)).
- **D2 A call is linked to a client when it is read, not when it is saved.** A call keeps only the outside number and its match key (the last 9 digits). The client card asks Counterparties for the phones of the client's contacts (every contact, each number of a field typed with several numbers) and shows the calls whose key matches; the internal number and its manager play no part. A phone added to a contact later shows its past calls at once, a client merge needs nothing, and one number shared by two clients shows in both cards.
- **D3 Two ways in, one upsert.** New calls arrive through Binotel's «API CALL COMPLETED» webhook within seconds. A background task «Дзвінки Binotel» of «Фонові задачі» (Cloud Scheduler tick → `brevierp-tasks` job, [ADR-0010](../../../architecture/decisions/0010-scheduler-tick-for-background-tasks.md)) re-reads the recent period, so a webhook that was lost is caught up, and loads the history backwards. Both add a call by its Binotel id (`generalCallID`) or refresh it; a repeat writes nothing. No Pub/Sub, Hangfire or in-process timer.
- **D4 History for the whole period, in 24-hour windows.** Binotel gives at most 24 hours per call list request; as Binotel support advised (2026-02-19, passed on by the client 2026-12-13), each window reads `stats/incoming-calls-for-period` and `stats/outgoing-calls-for-period`, and a call without `callType` takes its list's direction. The task walks backwards from its first run window by window, one `SaveChanges` per batch of windows, remembering where it stopped (`CallSync`), and stops after 180 empty days in a row (no calls before the account existed) or at 2010-01-01. Each run works at most 25 minutes, so the history fills over several hourly runs without one long job.
- **D5 Recording on demand.** Binotel's recording links expire, so they are not stored. «Слухати» asks `stats/call-record` for the call at that moment and plays the returned link.
- **D6 Manager = internal number.** Binotel says which internal number (line) took or made a call. «Телефонія Binotel» maps an internal number to a Brevi staff member; the card shows that person, else the employee name Binotel sent, else the number. The name is saved with the mapping, so a blocked account keeps its name on old calls. Internal numbers seen in calls but not mapped are listed on the page with Binotel's name and call count.
- **D7 Off without secrets.** Settings `Binotel__Key`, `Binotel__Secret` and `Binotel__WebhookToken` come from Secret Manager (`binotel-key`, `binotel-secret`, `binotel-webhook-token`) and are attached by the deploy only when they exist. Without key and secret the task does nothing and says so, «Слухати» answers 503 «Binotel не підключено», and the card says Binotel is not connected; without the token the webhook answers 404. Deploys never fail for a missing Binotel secret. Key, secret and token are never logged or returned.
- **D8 Webhook authenticity.** Binotel sends no signature. The webhook URL carries a long random token (`/api/telephony/binotel/webhook/{token}`, compared in constant time); optionally `Binotel__CompanyId` must match the `companyID` of the call and `Binotel__AllowedIps` lists Binotel's addresses (the real client address is restored from the trusted Cloudflare proxy). The webhook only adds or refreshes a call; the next task run re-reads the period from the API with the key, so a forged call cannot change a real one for long.
- **D9 Read-only for managers.** Calls are not edited or deleted in Brevi.

## Rules

- **R-01 Call.** A call has its Binotel id (> 0, unique), start time (UTC), direction (incoming `callType` 0, outgoing 1), outside number (as Binotel sent it, ≤ 30 characters, at least 3 digits; match key = last 9 digits, or all digits when fewer), internal number (≤ 20, optional), Binotel employee name (≤ 200, optional), waiting and talk seconds (≥ 0) and Binotel's `disposition` (≤ 30) with its outcome: `ANSWER`, `TRANSFER` → «Розмова»; `NOANSWER`, `CANCEL` → «Без відповіді»; `BUSY` → «Зайнято»; `CONGESTION`, `CHANUNAVAIL`, `FAILED` → «Не вдалося»; `VM`, `VM-SUCCESS` → «Голосова пошта»; anything else → «Інше». A call is **missed** when it is incoming and its outcome is not «Розмова». It has a **recording** when its outcome is «Розмова» and the talk lasted more than 0 seconds.
- **R-02 Upsert.** A call whose Binotel id is new is added; a known one takes the new facts, and when nothing differs nothing is written and `Version` stays. A racing insert of the same id (webhook and task together) is caught by the unique index: the webhook answers 200, the task run retries the batch on its next step.
- **R-03 Webhook.** `POST /api/telephony/binotel/webhook/{token}`, anonymous, form (`callDetails[generalCallID]=…`, as Binotel posts it) or JSON (`{"requestType":…,"callDetails":{…}}`). A wrong token → 401, no token configured → 404, a `companyID` or address outside the settings → 401. `requestType` other than `apiCallCompleted` (for example `apiCallSettings`) → 200 `{}` with nothing saved, so Binotel routes the call as usual. A call that breaks R-01 → 400 with the reason; it is logged without the token.
- **R-04 Task «Дзвінки Binotel»** (`binotel-calls`, every hour, on from the start, 30 minutes at most; changed 19.12.2026 so no admin step is needed, migration `EnableBinotelCallsTask` switched on the existing row). Each step plans up to 30 windows of ≤ 24 hours: first the recent period from 2 hours before where the last run stopped up to now, then history windows backwards from where the history stopped; it reads them in order, stops at the first failure, upserts every call read, moves the cursors only over the windows read, and saves once. The run repeats steps until the history is done and the recent period is caught up, or 25 minutes pass. Without key and secret it does nothing and reports «Binotel не підключено…». A Binotel failure saves the reason on `CallSync`, keeps what was read and fails the run with the reason.
- **R-05 Binotel requests.** `POST {BaseUrl}{method}.json` with JSON body holding `key`, `secret` and the method's parameters (default base `https://api.binotel.com/api/4.0/`; history `stats/incoming-calls-for-period` and `stats/outgoing-calls-for-period`, recording `stats/call-record`), at most `Binotel:RequestsPerMinute` (60) a minute, one wait of 30 seconds and retry on error 106 «too frequent», 30-second timeout. Answer `status` other than `success`, HTTP error, network failure or bad JSON → a Ukrainian reason without key or secret. Error 120 → «компанію в Binotel вимкнено», 121 → «невірний ключ або секрет».
- **R-06 Client calls.** `GET /api/telephony/customers/{customerId}/calls?kind&page&pageSize`: the calls whose match key is one of the client's contact phones, newest first, paged (1–100, default 20); `kind` = `all` (default), `incoming`, `outgoing`, `missed`. The answer says whether Binotel is connected and whether the client has phones; an unknown client → 404 «Клієнта не знайдено.». Each row: id, start time, direction, missed, outcome, outside number, internal number, manager name (R-07), waiting and talk seconds, has recording.
- **R-07 Manager name.** The staff name saved on the internal number's mapping, else Binotel's employee name, else null.
- **R-08 Recording.** `GET /api/telephony/calls/{id}/recording` → `{ url }` from `stats/call-record`. Unknown call → 404; a call without a recording (R-01) → 409 «У цього дзвінка немає запису.»; Binotel not connected or failed → 503 with the reason; Binotel answers without a link → 409 «Binotel не має запису цього дзвінка.».
- **R-09 Internal numbers.** «Телефонія Binotel» lists the mappings (number, staff member, call count, Binotel's last employee name) and the numbers seen in calls without a mapping. Add: number of 1–10 digits, unique («Цей внутрішній номер уже прив'язано.»), staff member who is an active Brevi user; change the staff member; delete the mapping. Mappings change no call.
- **R-10 Status.** `GET /api/telephony/status`: key and secret set, webhook token set, the time up to which recent calls are loaded, how far back the history reached and whether it is done, last run, last error, number of calls. Never the secrets.
- **R-11 Access.** Page `calls` «Дзвінки» (group «Менеджер сервісу», View: the card tab and «Слухати»; defaults Admin and Manager). Page `telephony-settings` «Телефонія Binotel» (group «Адміністрування», View: status and numbers; Edit: change the numbers; default Admin). Both pages give their defaults to roles saved earlier (`DefaultsForSavedRoles`). The director always passes.

## Scenarios

- **SC-01** A client calls the shop; Binotel posts «API CALL COMPLETED»; the call appears on the client's «Дзвінки» tab within the polling interval, incoming, with the manager of the line and «Слухати».
- **SC-02** Nobody picks up: the call is incoming, «Без відповіді», marked missed; the filter «Пропущені» shows it.
- **SC-03** A manager calls a client: outgoing, «Розмова 3:25».
- **SC-04** The same webhook comes twice, or the task reads a call already sent by the webhook: one call, nothing written the second time.
- **SC-05** The webhook was down for an hour: the next task run reads the last hours and adds the missed calls.
- **SC-06** First run with a key: the task loads the last hours, then history backwards, 30 days a step, until 180 empty days; the status shows how far it reached.
- **SC-07** Binotel answers error 121: the run fails with «Binotel: невірний ключ або секрет…», the status shows it, nothing read is lost.
- **SC-08** No key and secret: the task reports «Binotel не підключено…», the card says «Binotel ще не підключено», «Слухати» is 503; no token: the webhook is 404; the deploy still succeeds.
- **SC-09** A request with a wrong token, an unknown `companyID` or from an address outside the list: 401, nothing saved.
- **SC-10** A phone is added to a client's contact: its earlier calls show in the card at once.
- **SC-11** The admin maps internal number 901 to Олена: every call of 901 shows «Олена»; deleting the mapping shows Binotel's name again.
- **SC-12** A user without «Дзвінки» does not see the tab and gets 403 from the API; a Manager cannot change internal numbers (403).

## HTTP

| Method, route | operationId | Access | Body / answer |
| --- | --- | --- | --- |
| POST `/api/telephony/binotel/webhook/{token}` | `receiveBinotelWebhook` (not in the OpenAPI document) | anonymous, token | form or JSON (R-03) → 200 `{}`; 400, 401, 404 |
| GET `/api/telephony/customers/{customerId}/calls?kind&page&pageSize` | `getCustomerCalls` | `calls` View | `CustomerCallsDto { items: CustomerCallDto[], page, pageSize, total, connected, hasPhones }`; 400, 404 |
| GET `/api/telephony/calls/{id}/recording` | `getCallRecording` | `calls` View | `CallRecordingDto { url }`; 404, 409, 503 |
| GET `/api/telephony/status` | `getTelephonyStatus` | `telephony-settings` View | `TelephonyStatusDto` (R-10) |
| GET `/api/telephony/lines` | `getInternalLines` | `telephony-settings` View | `InternalLinesDto { lines: InternalLineDto[], unassigned: UnassignedLineDto[] }` |
| GET `/api/telephony/lines/staff` | `getTelephonyStaff` | `telephony-settings` View | `TelephonyStaffDto[] { id, name }`: active users with the Admin or Manager role |
| POST `/api/telephony/lines` | `createInternalLine` | `telephony-settings` Edit | `{ number, staffUserId }` → `{ id }`; 400, 409 |
| PUT `/api/telephony/lines/{id}` | `updateInternalLine` | `telephony-settings` Edit | `{ staffUserId }` → 204; 400, 404 |
| DELETE `/api/telephony/lines/{id}` | `deleteInternalLine` | `telephony-settings` Edit | 204; 404 |

Validators: `RecordBinotelCallValidator`, `SyncBinotelCallsValidator`, `GetCustomerCallsValidator`, `GetCallRecordingValidator`, `CreateInternalLineValidator`, `UpdateInternalLineValidator`, `DeleteInternalLineValidator`, Ukrainian messages.

**Rate limit decision:** the webhook is called by Binotel's servers, not a browser; like the Telegram webhook it names no policy, is listed in `RateLimitCoverageTests.Unnamed`, and stays under the global soft limit per address (a burst of calls from one Binotel address fits it: the shop has a few lines). The reads and the three small writes are cheap signed-in calls under the global soft limit. The recording read calls Binotel once per press; the global limit is enough ([rate limit rules](../../../standards/rate-limit-rules.md)).

**Idempotency decision:** calls are upserted by Binotel's `generalCallID` under a unique index: a repeated webhook, Binotel's own retries (up to 7) and the task's overlap add nothing (R-02). Internal numbers are unique; a double «Додати» gets 409 on the second press, never a duplicate. No `requestId` is needed: nothing creates money, stock, a numbered document or an outside message ([idempotency rules](../../../standards/idempotency-rules.md)).

## Data (schema `telephony`)

Tables in [the database map](../../../architecture/data-model/telephony.md).

- `Calls`: `Id uuid` (UUID v7) PK; `BinotelCallId bigint` unique; `StartedAt`; `Direction smallint`; `Outcome smallint`; `Disposition varchar(30)`; `ExternalNumber varchar(30)`, `ExternalKey varchar(9)`; `InternalNumber varchar(20) null`; `EmployeeName varchar(200) null`; `WaitSeconds`, `TalkSeconds int`; `CreatedAt`, `UpdatedAt`; `Version` (concurrency token). Indexes (`ExternalKey`, `StartedAt` desc) for the card, (`InternalNumber`) for the numbers page.
- `InternalLines`: `Id uuid` PK; `Number varchar(10)` unique; `StaffUserId int` (Identity user, no FK); `StaffName varchar(200)`; `CreatedAt`, `UpdatedAt`; `Version`.
- `CallSyncs`: one row, `Id int` = 1; `RecentUntil`, `HistoryCursor`, `HistoryCompletedAt null`, `EmptyDaysInRow int`, `LastRunAt null`, `LastError varchar(500) null`, `Version`.
- Rollout: the migration runs in the deploy before the API (new schema, nothing else changes). Rollback: revert the code; the schema stays and is ignored, or `DROP SCHEMA telephony CASCADE` when abandoned.

## Design

| Layer | Path (under `src/Modules/Telephony/`) | Responsibility |
| --- | --- | --- |
| Domain | `Telephony.Domain/Calls/` (`Call`, `CallFacts`, `ValueObjects/`, `Enums/`) | call and its rules (R-01, R-02) |
| Domain | `Telephony.Domain/Lines/` (`InternalLine`, `InternalNumber`) | internal number mapping (R-09) |
| Domain | `Telephony.Domain/Sync/` (`CallSync`, `CallWindow`) | window plan and cursors (D4, R-04) |
| Application | `Features/Calls/Commands/{RecordBinotelCall,SyncBinotelCalls}/`, `Features/Calls/Shared/` (upsert, Binotel field reader) | R-02–R-04 |
| Application | `Features/Calls/Queries/{GetCustomerCalls,GetCallRecording}/` | R-06–R-08 |
| Application | `Features/Lines/{Commands,Queries}/…`, `Features/Sync/Queries/GetTelephonyStatus/` | R-09, R-10 |
| Infrastructure | `Persistence/`, `Integrations/Binotel/` (HTTP client, options, parser), `Adapters/Counterparties/`, `Adapters/Identity/` | schema, R-05, phones and staff |
| Api | `Endpoints/{Binotel,Calls,Lines,Sync}/`, `Access/TelephonyAccess.cs` | HTTP, R-03, R-11 |
| Counterparties | `ICustomerDirectory.FindPhoneNumbersAsync`, query `GetCustomerPhones` | the client's contact phones (digits) |
| Identity | `AccessCatalog`: `calls`, `telephony-settings` | R-11 |
| Scheduling, Host.Seed | `ScheduledTaskCatalog` `binotel-calls`, `Jobs/Tasks/Telephony/BinotelCallsTaskRunner` | R-04 |
| Deploy | `deploy-cloudrun.yml` step «Find Binotel secrets» | D7 |

## Tasks and evidence

- **TS-01** Domain (`tests/UnitTests/Telephony/Domain`): `CallTests` (facts, outcome table, missed, recording, refresh with and without change, invalid facts), `InternalLineTests`, `CallSyncTests` (window plan, cursors, 180 empty days, floor, partial apply).
- **TS-02** Binotel (`tests/UnitTests/Telephony/Binotel`): `BinotelCallReaderTests` (form keys, JSON, numbers as text, missing fields), `BinotelApiClientTests` (incoming and outgoing lists, body with key and secret, object keyed by id, empty array, error 106 retry, 120, 121, HTTP and JSON failures, no key, https-only recording link), `BinotelSettingsTests` (off without secrets, token, company, addresses).
- **TS-03** Commands (`tests/UnitTests/Telephony/Application`): `CallCommandsTests` (SC-01, SC-04–SC-08: upsert and repeat, refresh, invalid call, not connected, first and next step, overlap, failure keeps what was read), `InternalLinesTests` (R-09), `TelephonyValidatorsTests`.
- **TS-04** Queries: `CallQueriesTests` (match by last 9 digits whatever the format, kinds, paging, manager name, no phones, unknown client, not connected, «Слухати» statuses, status).
- **TS-05** Webhook endpoint: `tests/HostApiTests/BinotelWebhookEndpointTests` (SC-09, form and JSON, `apiCallSettings`, 401 token and company, 404 without token, 400 without id); `tests/UnitTests/Telephony/Api` `TelephonyContractTests`, `TelephonyAccessTests` (SC-12).
- **TS-06** Architecture: `TelephonyDependencyTests`, module lists, endpoint snapshot, rate limit and anonymous lists, `openapi.json`, `JobDependencyTests` (thin runner).

Evidence 2026-12-13: `UnitTests.Telephony` 102 passed; `HostApiTests` 106 passed; `ArchitectureTests` 161 passed; `check_module_maps.py` clean.

## Open

- **Not checked against a live Binotel account** (no key in development). Field names and the 24-hour limit follow the public documentation at developers.binotel.ua and are read tolerantly; the first run's summary and the status page show what came back.
- **Binotel's webhook format** (form or JSON) is not stated in its documentation; both are accepted.
- **Calls of leads** (numbers of «Ліди» without a client) are stored but not shown anywhere yet; a lead card tab can read them the same way later.
- **Storage:** calls are kept forever, like deals. A busy shop (≈ 100 calls a day) adds ≈ 36 000 rows a year, small for PostgreSQL.
