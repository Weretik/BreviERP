# SHP-001 — «Відправки»: delivery addresses and Nova Poshta waybills in the client card

**Status:** implemented 2026-12-19 (branch `feat/customer-shipments-tab`), not yet connected to a live Nova Poshta key (no key in development). **Date:** 2026-12-19. **Module:** Shipping (new, schema `shipping`, [ADR-0027](../../../architecture/decisions/0027-shipping-module.md)). **Owner decision:** 2026-12-19, client acceptance correction 10 («Відправки: адреси доставки клієнта і ТТН Нової пошти»); the owner asked for the full cycle and to proceed by the project rules without a separate «yes». **Frontend:** brevi-web, tab «Відправки» of the client card and page «Адміністрування → Нова пошта», same branch name.

## Why

Brevi sends finished orders to clients by Nova Poshta. Today the delivery addresses live in the managers' heads and in KeepinCRM notes, and the waybill numbers (ТТН) in the Nova Poshta cabinet, so a manager who opens a client in Brevi cannot see where the client's parcels go, what was sent and whether it arrived. The client asked for a tab «Відправки» in the client card: the client's delivery addresses and the Nova Poshta waybills with their status.

## Decisions

- **D1 Own module.** Shipping is a new module with schema `shipping`, not a part of Counterparties or Crm: it talks to an outside system (Nova Poshta) with its own failures and pace, has a background task, and grows independently of clients. It reads clients through `Counterparties.Contracts` (`ICustomerDirectory`: internal id and active client by public id) and stores the internal `CustomerId` without a foreign key. It implements the Counterparties port `ICustomerUsageSource`, so the KeepinCRM client sync hides, never deletes, a client with addresses or shipments. Nobody reads Shipping yet; `Shipping.Contracts` is empty ([ADR-0027](../../../architecture/decisions/0027-shipping-module.md)).
- **D2 A shipment keeps a copy of the address.** A waybill is added with one of the client's addresses; the shipment stores the address content (kind, city, point, recipient, phone, label, comment). Changing or removing the address later changes no shipment: the card shows where the parcel really went.
- **D3 Read-only Nova Poshta, off without a key.** Brevi only reads statuses (`TrackingDocument.getStatusDocuments`); waybills are made in the Nova Poshta cabinet and typed or pasted into Brevi. The key `NovaPoshta__ApiKey` comes from Secret Manager (`nova-poshta-api-key`) and is attached by the deploy only when it exists. Without it addresses and waybills work, «Оновити статус» answers 503 «Нову пошту не підключено…», the task does nothing and says so; deploys never fail for it. The key is never logged or returned.
- **D4 Statuses by a background task, no broker.** «Статуси Нової пошти» (`nova-poshta-tracking`) of «Фонові задачі» (Cloud Scheduler tick → `brevierp-tasks` job, [ADR-0010](../../../architecture/decisions/0010-scheduler-tick-for-background-tasks.md)) asks once an hour about unfinished shipments sent in the last 60 days. «Оновити статус» asks about one shipment at once. No Pub/Sub, Hangfire or Nova Poshta webhook.
- **D5 Deferred.** A link to a production order or a deal, creating waybills from Brevi, Ukrposhta and self-pickup are not in this version; the questions are in the client's correction sheet (item 10). Adding a link later is a nullable column and a port, with no change to what is stored now.

## Rules

- **R-01 Address.** Kind `branch` «Відділення», `postomat` «Поштомат» or `courier` «Кур'єр»; city 1–100 characters; point (branch or locker number, or street, house and flat) 1–200; recipient 1–150; phone a Ukrainian number given in any common form («067 123-45-67», «+380 67 123 45 67») and kept as 12 digits `380XXXXXXXXX`; label ≤ 100 and comment ≤ 500, optional. Texts are trimmed. Title: «Київ, відділення №12», «Київ, поштомат №5», «Київ, вул. Січових Стрільців, 5».
- **R-02 Address book.** One book per client (unique `CustomerId`), at most 20 addresses («У клієнта може бути до 20 адрес. Видаліть непотрібну.», 409). The first address is the default; «Основна» makes another the default, so a client has exactly one; removing the default makes the newest remaining one the default. Addresses are listed default first, then newest. A client archived in «Контрагенти» keeps its addresses visible; adding needs an active client (404 otherwise).
- **R-03 Shipment.** A waybill (ТТН) of 14 digits, spaces and dashes dropped, unique in Brevi («Ця ТТН уже є в CRM. Перевірте номер.», 409, also on a racing second add); sent on a day not after today (Kyiv); seats 1–99; comment ≤ 500; one of this client's addresses (400 «Оберіть адресу доставки клієнта…» otherwise). A new shipment has state «Не перевірено».
- **R-04 Change and removal.** A shipment can be changed until Nova Poshta says it was received (409 «Відправку вже отримано, змінити її не можна.»); a new waybill number clears the status. Removal deletes the shipment from Brevi only; nothing changes at Nova Poshta. A repeated removal answers 204.
- **R-05 Client's shipments.** `GET …/customers/{customerId}/shipments?filter&page&pageSize`: newest sent first, paged (1–100, default 20); filter `all` (default), `active` (not received, returned or deleted), `received`. The answer says whether Nova Poshta is connected. Each row: waybill, sent on, seats, comment, address copy, state, Nova Poshta's status text, planned delivery day, received at, last checked at, whether it can be changed.
- **R-06 Nova Poshta status.** `POST {BaseUrl}` (default `https://api.novaposhta.ua/v2.0/json/`) with `modelName` `TrackingDocument`, `calledMethod` `getStatusDocuments` and up to 100 `{ DocumentNumber, Phone }` (the recipient's phone of the address copy, so Nova Poshta gives the full status), 30-second timeout. `success` other than true, HTTP error, network failure or bad JSON → a Ukrainian reason without the key. The state follows `StatusCode`: 1, 12 «Створено»; 2 «Видалено»; 3 «Не знайдено»; 4, 41, 5, 6, 101, 104, 111, 112 «В дорозі»; 7, 8 «У відділенні»; 9, 10, 11, 106 «Отримано»; 102, 103, 105, 108 «Повернення»; any other «Інше». Received, returned and deleted are final. Dates (`ScheduledDeliveryDate`, `RecipientDateTime` or `ActualDeliveryDate`) are read in several formats as Kyiv time; one not understood stays empty. Checking always records the time; the shipment's version moves only when the status changed.
- **R-07 Task «Статуси Нової пошти»** (`nova-poshta-tracking`, every hour, off until the owner switches it on, 10 minutes at most). Asks about up to 1000 unfinished shipments sent in the last 60 days, the never or longest unchecked first, 100 a request, stops at the first failure, saves once and records the run (time, checked, changed, error) on `TrackingSync`. A Nova Poshta failure fails the run with its reason after it is recorded; a save race repeats the run (at most 3 times).
- **R-08 Access.** Page `shipments` «Відправки» (group «Менеджер сервісу»; View: the tab and «Оновити статус»; Create: add addresses and waybills; Edit: change them and choose the default; Delete: remove them; defaults Admin and Manager, all actions). Page `nova-poshta-settings` «Нова пошта» (group «Адміністрування», View; default Admin). Both give their defaults to roles saved earlier. The director always passes.
- **R-09 Status page.** `GET /api/shipping/settings/status`: whether the key is set, the last run of the task (time, checked, changed, error), how many shipments the task follows now and how many there are. Never the key.
- **R-10 Journal.** Adding, changing, making default and removing an address, and adding, changing and removing a shipment are written to «Журнал дій» through the module's outbox (subjects «Адреса доставки», «Відправка»).

## Scenarios

- **SC-01** A manager opens a client without addresses, adds «Київ, відділення №12, Олена Коваль, 067 123-45-67»: it is the default; the phone shows as +380 67 123 45 67.
- **SC-02** The same form is sent twice (double click, retry): one address.
- **SC-03** The manager adds ТТН 20450123456789 with that address; the client's address later moves to Одеса; the shipment still shows Київ.
- **SC-04** The same ТТН is added to another client: 409 «Ця ТТН уже є в CRM. Перевірте номер.».
- **SC-05** «Оновити статус» with a key: «У відділенні», planned delivery date; without a key: 503 «Нову пошту не підключено…» and the tab says statuses are not refreshed.
- **SC-06** The hourly task: shipments of the last 60 days get their status; one received becomes final and is not asked again; a shipment sent 61 days ago is not asked.
- **SC-07** Nova Poshta answers an error: the task fails with «Нова пошта повернула помилку: …», the page «Нова пошта» shows it, nothing else is lost.
- **SC-08** A received shipment cannot be changed; it can be removed.
- **SC-09** A user without «Відправки» does not see the tab and gets 403 from the API; a Manager does not see «Нова пошта».

## HTTP

| Method, route (under `/api/shipping`) | operationId | Access | Body / answer |
| --- | --- | --- | --- |
| GET `customers/{customerId}/addresses` | `getCustomerAddresses` | `shipments` View | `DeliveryAddressDto[]`; 404 |
| POST `customers/{customerId}/addresses` | `createDeliveryAddress` | `shipments` Create | R-01 fields + `requestId` → 201 (repeat 200) `DeliveryAddressDto`; 400, 404, 409 |
| PUT `addresses/{id}` | `updateDeliveryAddress` | `shipments` Edit | R-01 fields → `DeliveryAddressDto`; 400, 404, 409 |
| POST `addresses/{id}/default` | `setDefaultDeliveryAddress` | `shipments` Edit | 204; 404, 409 |
| DELETE `addresses/{id}` | `deleteDeliveryAddress` | `shipments` Delete | 204; 409 |
| GET `customers/{customerId}/shipments?filter&page&pageSize` | `getCustomerShipments` | `shipments` View | `ShipmentsPageDto { items, page, pageSize, total, connected }`; 400, 404 |
| POST `customers/{customerId}/shipments` | `createShipment` | `shipments` Create | `{ waybillNumber, sentOn, seats, comment, addressId, requestId }` → 201 (repeat 200) `ShipmentDto`; 400, 404, 409 |
| PUT `shipments/{id}` | `updateShipment` | `shipments` Edit | same without `requestId` → `ShipmentDto`; 400, 404, 409 |
| DELETE `shipments/{id}` | `deleteShipment` | `shipments` Delete | 204; 409 |
| POST `shipments/{id}/refresh` | `refreshShipmentStatus` | `shipments` View, `HeavyOperation` | `ShipmentDto`; 404, 409, 503 |
| GET `settings/status` | `getShippingStatus` | `nova-poshta-settings` View | `ShippingStatusDto` (R-09) |

Validators for every command and query, Ukrainian messages.

**Rate limit decision:** reads and address and shipment writes are cheap signed-in calls under the global soft limit. «Оновити статус» calls Nova Poshta on each press, so it names `HeavyOperation`. The task runs in the job, not over HTTP ([rate limit rules](../../../standards/rate-limit-rules.md)).

**Idempotency decision:** adding an address or a shipment takes a `requestId` saved with the row under a unique filtered index and a hash of the fields: a repeat returns the first result (200), the same id with other fields answers 409, a racing copy is caught by the index, never 500. The waybill number is unique too. Changes, «Основна» and removals are naturally repeatable. The task reads statuses and writes only what changed; a rerun does the same work again harmlessly ([idempotency rules](../../../standards/idempotency-rules.md)).

## Data (schema `shipping`)

Tables in [the database map](../../../architecture/data-model/shipping.md).

- `AddressBooks`: `Id uuid` (v7) PK; `CustomerId bigint` unique (Counterparties client, no FK); `CreatedAt`, `UpdatedAt`; `Version` (concurrency token).
- `DeliveryAddresses`: `Id uuid` PK; `AddressBookId` FK cascade; `Kind smallint`, `City`, `Point`, `RecipientName`, `RecipientPhone varchar(12)`, `Label`, `Comment`; `IsDefault`; `RequestId uuid null` unique when set, `RequestHash`; `CreatedAt`, `UpdatedAt`.
- `Shipments`: `Id uuid` PK; `CustomerId bigint` (indexed); `WaybillNumber varchar(14)` unique; `SentOn date`, `Seats`, `Comment`; address copy `Address*` columns; `State smallint`, `StatusCode`, `StatusText`, `ScheduledOn date null`, `ReceivedAt null`, `CheckedAt null` (index `State, CheckedAt`); `RequestId` unique when set, `RequestHash`; `CreatedAt`, `UpdatedAt`, `Version`.
- `TrackingSyncs`: one row, `Id int` = 1; `LastRunAt`, `LastChecked`, `LastChanged`, `LastError varchar(500)`, `Version`.
- `OutboxMessages`: the module's outbox for «Журнал дій».
- Rollout: the migration `InitialShipping` runs in the deploy before the API (new schema, nothing else changes). Rollback: revert the code; the schema stays and is ignored, or `DROP SCHEMA shipping CASCADE` when abandoned.

## Design

| Layer | Path (under `src/Modules/Shipping/`) | Responsibility |
| --- | --- | --- |
| Domain | `Shipping.Domain/Addresses/` (`AddressBook` root → `DeliveryAddress`; `Content/` `AddressContent`, `RecipientPhone`, `DeliveryKind`; `Events/`) | R-01, R-02, R-10 |
| Domain | `Shipping.Domain/Shipments/` (`Shipment` root, `WaybillNumber`, `ShipmentDetails`; `Tracking/` states and `WaybillStatus`; `Events/`) | R-03, R-04, R-06, R-10 |
| Domain | `Shipping.Domain/Sync/` (`TrackingSync`) | R-07 |
| Application | `Features/Addresses/{Commands,Queries,Shared}/` | R-01, R-02 |
| Application | `Features/Shipments/{Commands,Queries,Shared}/` | R-03–R-05 |
| Application | `Features/Tracking/` (`RefreshShipmentStatus`, `SyncShipmentStatuses`, `GetShippingStatus`, `Shared/WaybillTracker`) | R-06, R-07, R-09 |
| Application | `Features/Activity/EventHandlers/` (`AddressActivity`, `ShipmentActivity`) | R-10 |
| Infrastructure | `Persistence/`, `Integrations/NovaPoshta/` (client, parser, options, settings), `Adapters/Counterparties/` (`CustomerLookup`, `ShippingCustomerUsage`) | schema, R-06, D1 |
| Api | `Endpoints/{Addresses,Shipments,Settings}/`, `Access/ShippingAccess.cs` | HTTP, R-08 |
| Identity | `AccessCatalog`: `shipments`, `nova-poshta-settings` | R-08 |
| Scheduling, Host.Seed | `ScheduledTaskCatalog` `nova-poshta-tracking`, `Jobs/Tasks/ClientCard/NovaPoshtaTrackingTaskRunner` | R-07 |
| Deploy | `deploy-cloudrun.yml` step «Find Nova Poshta secret» | D3 |

## Tasks and evidence

- **TS-01** Domain (`tests/UnitTests/Shipping/Domain`): `AddressBookTests` (content rules, phone forms, default, 20 limit, change, removal, events), `ShipmentTests` (waybill forms, details, edit until received, status mapping, version only on change, tracking window).
- **TS-02** Application on SQLite (`tests/UnitTests/Shipping/Application`): `AddressCommandsTests` (SC-01, SC-02, archived client), `ShipmentCommandsTests` (SC-03, SC-04, SC-08, filters), `TrackingTests` (SC-05–SC-07), `ShippingValidatorsTests`.
- **TS-03** Nova Poshta (`tests/UnitTests/Shipping/NovaPoshta`): `NovaPoshtaApiClientTests` (request body, statuses and dates, no key, error answer without the key, HTTP and JSON failures, settings).
- **TS-04** API: `ShippingContractTests` (operation, page, action, tag), `ShippingAccessTests` (SC-09); `tests/HostApiTests` endpoint snapshot and rate limit coverage; `openapi.json`.
- **TS-05** Architecture: `ShippingDependencyTests` (only Counterparties.Contracts and ActivityLog.Contracts, nobody references Shipping, own schema and history), module lists, folder size.

Evidence 2026-12-19: `UnitTests.Shipping` 79 passed; `HostApiTests` 104 passed; `ArchitectureTests` 169 passed; `check_module_maps.py` clean.

## Audit 2026-12-19

- **Boundaries:** Shipping references only `Counterparties.Contracts` (customer lookup, `ICustomerUsageSource`) and `ActivityLog.Contracts`; no module references Shipping; own schema `shipping` and migration history (`ShippingDependencyTests`).
- **DDD:** `AddressBook`, `Shipment` and `TrackingSync` are the only roots (`IAggregateRoot`); addresses change only through `AddressBook`; typed ids and value objects (`AddressContent`, `RecipientPhone`, `WaybillNumber`, `ShipmentDetails`, `WaybillStatus`) are `readonly record struct` with factories returning a result.
- **CQRS and database:** reads are projections with `AsNoTracking`; one `SaveChanges` per command; the waybill number and the address book per client have unique indexes, creates a `requestId` under a filtered unique index; statuses are asked in batches of 100, never one query per row.
- **Structure:** every folder ≤ 6 code files (`FolderSizeTests`); the largest file is `Shipment.cs`, 137 lines.
- **Security:** the Nova Poshta key comes only from Secret Manager (`NovaPoshta__ApiKey`), is never logged or returned; the settings endpoint says only whether it is set. Rate limits: `HeavyOperation` on «Оновити статус», the global limit on the rest.
- **Re-audit 2026-12-19 (after merge):** the claim «reads are projections» did not hold: `GetCustomerShipments`, `GetCustomerAddresses` and `GetShippingStatus` loaded the entities without tracking and mapped them in memory, against the module rule «queries read through projections straight to DTOs, never load aggregates to map them». Fixed: `ShipmentDto.Projection` and `DeliveryAddressDto.Projection` select only the columns (the kind name and the title come from `AddressContent.TitleOf` on the client), and the status page selects the sync row's columns. Commands still answer with the changed shipment or address, as the other modules do. The admin's controller hooks moved from `components/` to `feature/src/hooks/` and the tab got tests for the address and waybill actions (brevi-web, same branch `fix/shipping-files-audit-findings`).
- **Findings:** none blocking. `ShippingCustomerUsage` reads every client with addresses or shipments at once; fine at hundreds of clients, to revisit if it grows to tens of thousands.

## Open

- **Not checked against a live Nova Poshta key.** Field names and status codes follow the public API 2.0 documentation and are read tolerantly; the first run's summary and the page «Нова пошта» show what came back.
- **Client questions (correction sheet, item 10):** only Nova Poshta or also Ukrposhta and self-pickup; waybills made in the cabinet or from Brevi; a link to a production order or deal; the key handed to the owner personally.
