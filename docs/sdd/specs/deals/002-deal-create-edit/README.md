# DEAL-002 — «Угоди»: create and edit deals in Brevi

**Status:** implemented 2026-12-13 (branch `feat/deal-create-edit`, both repositories). **Date:** 2026-12-13. **Module:** Deals (schema `deals`). **Source:** client correction (Юлія Миколаївна, п. 3): a deal can be created from the client card or on «Угоди» with a chosen client; it is the same deal in both places and is edited in both. **Owner decision:** 2026-12-13, full cycle (plan, tests first, backend and frontend, audit). **Frontend:** brevi-web «Угоди» page and client card tab, same branch name. Builds on [DEAL-001](../001-deals-from-keepincrm/README.md), whose D3 («read-only in Brevi») this specification replaces.

## Why

Deals came only from KeepinCRM and were read-only. Brevi is leaving KeepinCRM, so managers must create new deals and keep the imported ones up to date in Brevi. While the import still runs, it must not throw away what was changed in Brevi.

## Decisions

- **D1 Same fields as an imported deal.** Title, client, responsible, funnel, stage, sum and currency, comment, result, opened and closed dates, lines (title, code, quantity, price). The client's text was cut off, so no field is invented; anything missing is a question to the client (see «Open»).
- **D2 Client required for a new deal.** A deal made in Brevi always has a client of «Контрагенти › Клієнти» (active, not merged; through `Counterparties.Contracts` `ICustomerDirectory.FindActiveAsync`); its current name is kept as the snapshot. An imported deal without a matched client may stay so when edited, or be linked to a client.
- **D3 Sums are counted in Brevi.** A Brevi line's sum is quantity × price (kopecks). A deal with lines has the sum of its lines; without lines the sum is typed. Imported totals stay as KeepinCRM sent them until the deal is edited.
- **D4 Brevi wins over KeepinCRM.** The first change in Brevi detaches the deal from the import: `KeepinCrmSyncedVersion` (the version the last import wrote, as tasks do in TSK-002 R-05) differs from `Version`, and «Оновити з KeepinCRM» then skips the deal and counts it as `changedInBrevi`. The column lives in the KeepinCRM partial class and goes away with the import (DEAL-001 D4).
- **D5 Names stay text.** *Replaced 2026-12-14 by [DEAL-003](../003-deal-retro-bonus-stages-staff-delete/README.md) D2–D3: stages from a list, the responsible a Brevi employee.* Responsible, funnel and stage remain names (as KeepinCRM gave them); the form suggests the names already used (`getDealOptions`) and allows a new one. A fixed list of stages or a link to staff is a later decision (see «Open»).
- **D6 No delete in this stage.** *Replaced 2026-12-14 by [DEAL-003](../003-deal-retro-bonus-stages-staff-delete/README.md) D4.* Not asked for; a deal is closed by its result.
- **D7 Rights.** The page `deals` gets the action Create. Edit means «change deals and refresh from KeepinCRM» (the import cannot overwrite Brevi changes any more, D4, so it is safe for the same people). Defaults: Admin and Manager View, Create, Edit; the Director always passes. A role saved earlier keeps what was ticked; the director ticks the new boxes in «Права доступу».

## Rules

- **R-01 Create.** `POST /api/deals` with `DealInput` makes a deal: client required and active (else 400 «Оберіть клієнта.» / 404 «Клієнта не знайдено…»), opened now when no date is given, sums by D3, lines in order; 201 with the card.
- **R-02 Repeat.** The body carries `requestId` (idempotency rules 2): saved with the deal under a unique partial index with the hash of the request; a repeat answers the first deal (200), the same id with other data 409 `RequestKeys.ConflictMessage`; a racing copy is caught by the index and answers the winner, never 500.
- **R-03 Edit.** `PUT /api/deals/{id}` with `DealInput` and `version`: every field and the lines are replaced as a whole. A stale version → 409 «Угоду вже змінив хтось інший. Оновіть сторінку.». Nothing differs → 200, nothing written, version stays. A changed client must be active; the same client keeps its name snapshot; an unlinked imported deal may stay unlinked (its name stays), a linked one cannot lose its client (400 «Оберіть клієнта.»). Unknown id → 404.
- **R-04 Invariants.** As DEAL-001 R-05 (title ≤ 500, names ≤ 300, three-letter currency, ≤ 500 lines, line title, quantity ≥ 0) plus: price ≥ 0, a typed sum ≥ 0, closed not before opened. Domain errors answer 400 with a Ukrainian message.
- **R-05 Import respects Brevi.** An edited imported deal (D4) is not refreshed; the import answer has `changedInBrevi`. A never-edited imported deal refreshes as before (DEAL-001 R-04) and stays in sync.
- **R-06 Options.** `GET /api/deals/options` gives the distinct responsible, funnel and stage names in use (each sorted, at most 200), for the form's suggestions and the stage filter.
- **R-07 Card.** `getDeal` adds `version` and `changedInBrevi` (true for an imported deal edited in Brevi) and the list row `createdInBrevi` is the absence of `keepinCrmAgreementId`.
- **R-08 Access.** See D7. Create = `RequireAccessAction(create)`, edit = `edit`, options = view.

## Scenarios

- **SC-01** On «Угоди» a manager presses «Нова угода», picks a client, types a title, adds two lines: the deal appears in the list and on the client's card tab with the sum of the lines.
- **SC-02** On a client card, tab «Угоди», «Нова угода» opens the same form with the client chosen; the saved deal is on «Угоди» too.
- **SC-03** Double press of «Створити»: one deal.
- **SC-04** A manager edits an imported deal (stage and a line); the next «Оновити з KeepinCRM» counts it in «змінено в Brevi» and keeps the edit.
- **SC-05** Two managers edit the same deal: the second save gets 409 and reloads.
- **SC-06** A user without Create sees no «Нова угода»; without Edit no «Редагувати»; the API answers 403.

## HTTP

| Method, route | operationId | Access | Body / answer |
| --- | --- | --- | --- |
| POST `/api/deals` | `createDeal` | Create | `CreateDealRequest { requestId?, title, customerId, responsibleName?, funnelName?, stageName?, total, currency?, comment?, result?, openedAt?, closedAt?, lines: [{ title, sku?, quantity, price }] }` → 201 `DealDetailDto`; 200 repeat; 400; 404 client; 409 |
| PUT `/api/deals/{id}` | `editDeal` | Edit | `EditDealRequest` = the same fields without `requestId`, plus `version` → 200 `DealDetailDto`; 400; 404; 409 stale |
| GET `/api/deals/options` | `getDealOptions` | View | `DealOptionsDto { responsibleNames[], funnelNames[], stageNames[] }` |

Validators: `CreateDealValidator`, `EditDealValidator` over the shared `DealInputValidator`, Ukrainian messages.

**Rate limit decision:** create and edit are cheap signed-in writes of one row with lines; the options read is a cheap signed-in read — all under the global soft limit ([rate limit rules](../../../standards/rate-limit-rules.md)).

**Idempotency decision:** create takes `requestId` (a deal holds money and becomes an order) stored with its hash on `Deals.RequestId` under a unique partial index (R-02). Edit is a replace guarded by `Version` (a repeat after a success gets 409 stale and reloads). The import stays an upsert by agreement id (DEAL-001) and now also checks `KeepinCrmSyncedVersion` before writing (R-05).

## Data (schema `deals`)

Migration `AddDealEditing`: `Deals.RequestId uuid null` (unique where not null), `Deals.RequestHash varchar(64) null`, `Deals.KeepinCrmSyncedVersion int null`; backfill `KeepinCrmSyncedVersion = Version` for imported deals, so they stay in sync. Additive and compatible with the previous release (old code ignores the columns). Rollback: revert the code; the columns are ignored.

## Design

| Layer | Path (under `src/Modules/Deals/`) | Responsibility |
| --- | --- | --- |
| Domain | `Deals.Domain/Deals/Deal.cs` (`Create`, `Edit`), `Deal.Request.cs` (request key), `ValueObjects/DealLineContent.Priced` | R-01–R-04 |
| Domain | `Deals.Domain/Deals/KeepinCrm/Deal.KeepinCrm.cs`, `KeepinCrmRefreshOutcome.cs` | D4, R-05 |
| Application | `Features/Deals/Commands/{CreateDeal,EditDeal}/`, `Features/Deals/Commands/Shared/` (input, validator, draft builder, client lookup port) | R-01–R-04 |
| Application | `Features/Deals/Queries/GetDealOptions/` | R-06 |
| Infrastructure | `Adapters/Counterparties/DealCustomerLookup.cs`, `Persistence/` + migration | D2, data |
| Api | `Endpoints/Deals/{CreateDeal,EditDeal,GetDealOptions}/` | HTTP, R-08 |
| Identity | `AccessCatalog`: `deals` VCE | D7 |

## Tasks and evidence

- **TS-01** Domain `DealEditingTests`: create (client required, sums, lines), edit (replace, no-op, version), import refresh skipped after an edit.
- **TS-02** Handlers `CreateDealHandlerTests`, `EditDealHandlerTests`: SC-01–SC-05 on SQLite, repeat and conflict, stale version, client rules; `ImportDealsFromKeepinCrmHandlerTests` `changedInBrevi`.
- **TS-03** `DealQueriesTests` options; `DealValidatorsTests` input; `DealsContractTests` operations, actions and access defaults (SC-06).
- **TS-04** Integration `DealsPersistenceTests`: migration with the new columns, unique `RequestId`.
- **TS-05** Endpoint snapshot, `openapi.json`, module and feature maps.

## Open (questions to the client)

- Which fields did the cut-off text ask for beyond those of an imported deal (for example payment, delivery date, link to a КП or a production order)?
- Should stages and funnels be a fixed list set in the admin instead of free names?
- Should «Відповідальний» be a Brevi user (manager) instead of a name?
- Should deals be deleted, or only closed with a result?

## Audit 2026-12-13

Final audit of the change against the module, database, idempotency and rate limit rules: aggregate root `Deal` with typed `DealId`, lines changed only through it, value objects `readonly record struct`, `Create`/`Edit` return `DomainResult`; reads are no-tracking projections (`DealCards`, options), never the write aggregate; one `SaveChanges` per command; `requestId` under a unique partial index with the race caught; edit guarded by `Version`; Counterparties reached only through `Counterparties.Contracts` (`ICustomerDirectory`); folders within six files (`FolderSizeTests`); no catch-all folders. Accepted: the commands answer the card through `Queries/GetDeal/DealCards` so all three return one shape. Evidence: unit 121, architecture 153, host API 100 (snapshot updated), integration `DealsPersistenceTests` 4 on PostgreSQL 16.
