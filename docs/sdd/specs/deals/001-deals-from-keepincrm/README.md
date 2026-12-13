# DEAL-001 — «Угоди»: deals kept in Brevi, filled from KeepinCRM

**Status:** backend implemented 2026-12-09 (branch `feat/keepincrm-tasks-deals-import`). **Date:** 2026-12-09. **Module:** Deals (new, schema `deals`). **Owner decision:** 2026-12-09, plan accepted («давай всем да»). **Frontend:** brevi-web «Угоди» page, separate change.

## Why

Brevi is leaving KeepinCRM. Clients already live in Crm («Клієнти»); the deals (KeepinCRM «угоди», agreements) do not. They are the history of what each client bought or discussed, at which stage and for how much, and managers need them in Brevi after KeepinCRM is switched off.

## Decisions

- **D1 All deals.** Every agreement is imported, archived and closed ones too; their result is kept (KeepinCRM `result`, or `archived` when only the archive flag is set).
- **D2 Lines only from the list.** Lines (KeepinCRM `jobs`) are read only when `GET /agreements` returns them. The import never calls `GET /agreements/{id}` per deal: thousands of extra requests under the limit of 100 a minute.
- **D3 Read-only in Brevi.** No create, edit or delete of deals in this stage; the deal module owns the data so later stages can add them. **Replaced 2026-12-13 by [DEAL-002](../002-deal-create-edit/README.md):** deals are made and edited in Brevi, and the import no longer overwrites a deal changed in Brevi.
- **D4 The KeepinCRM import is temporary.** Everything KeepinCRM-specific (agreement id, its last change time, the source, parser, lock, client lookup, endpoint) lives in `KeepinCrm/` folders and one partial class, so it is removed in one change when KeepinCRM is switched off; deals and their columns stay.
- **D5 Own module.** Deals is a new module, not part of Crm ([ADR-0022](../../../architecture/decisions/0022-deals-module.md)): Crm is already large, and deals will grow their own rules (stages, lines, orders). The client link is the client's public id, read through `Crm.Contracts` `ICustomerDirectory`; no foreign key across schemas. Updated by [CP-001](../../counterparties/001-counterparties-module/README.md): the directory is now `Counterparties.Contracts` `ICustomerDirectory` (adapter `Adapters/Counterparties`).
- **D6 Same KeepinCRM settings.** The import uses section `KeepinCrm` (`KeepinCrm__ApiKey` from Secret Manager, `BaseUrl`, `RequestsPerMinute`) like the client and supplier syncs. No new secret. The key is never logged or shown.
- **D7 One KeepinCRM reader and lock for every module** (added with [TSK-002](../../crm/009-keepincrm-tasks/README.md) D7). The page GET, header, pace, 429 retry and failure texts live once in `BuildingBlocks.Infrastructure/KeepinCrm/KeepinCrmPageClient`; this import keeps only its paging loop and parser. Every KeepinCRM import and sync (deals, tasks, leads, clients, suppliers) holds the one session advisory lock `KeepinCrmReadLock` (key 681025201, the key this import used alone before) from the first page to the save, so across modules and Cloud Run instances one run reads KeepinCRM at a time, under its 100 requests a minute per key.

## Rules

- **R-01 Read.** `GET {BaseUrl}agreements?page=N` with header `X-Auth-Token`, 25 agreements a page, pages 1…`pagination.total_pages`, at most 80 requests a minute (`KeepinCrm:RequestsPerMinute`, shared page client, D7; KeepinCRM allows 100 per key, shared with other syncs), one wait and retry on 429, a safety stop at `AgreementMaxPages` (1000). Every page is read before anything is written.
- **R-02 Add.** An agreement without a deal becomes a deal with its agreement id, title, client, responsible, funnel, stage, total and currency, comment, result, opened (KeepinCRM `created_at`) and closed time, and lines in order.
- **R-03 Tolerant reading.** Every field but the id may be missing or `null`; numbers may come as text. The list may be `agreements`, `items`, `data` or a root array. Names may be strings or objects with `name`. Missing title → «Угода #id»; missing total → the sum of the lines; missing currency → UAH; line without quantity → 1, without total → quantity × price. Text longer than a column is cut, so no deal is lost. Missing `created_at` keeps the saved opened time, or now for a new deal.
- **R-04 Refresh.** An existing deal (same agreement id) takes the new snapshot; when nothing differs nothing is written and `Version` stays. When lines differ they are replaced as a whole.
- **R-05 Invariants.** A deal has a title (≤ 500), names ≤ 300, a three-letter currency, a total rounded to kopecks, at most 500 lines; a line has a title and a quantity ≥ 0. An agreement that breaks them is skipped with its reason; the rest are saved.
- **R-06 One KeepinCRM run at a time, all or nothing.** The import holds the shared KeepinCRM read lock (D7); a second import, or any other KeepinCRM import or sync while it runs, answers 409 «Інший обмін з KeepinCRM … уже виконується…» before calling KeepinCRM. KeepinCRM unreachable, a bad answer, no key or too many pages → 503 with a Ukrainian reason ending «Дані в Brevi не змінено.», nothing written. Everything else is one `SaveChanges`; a concurrent change of a deal → 409 «Угоди змінилися під час імпорту…».
- **R-07 List.** Newest opened first (then id), paged (1–100, default 50). Search: every word of the input matches the title or the client name (escaped `ILIKE`, trigram index). Filters `stage` (exact KeepinCRM name) and `customerId` (public id of «Клієнти») combine with it.
- **R-08 Card.** Every field of the deal and its lines in order; unknown id → 404 «Угоду не знайдено.».
- **R-09 Access.** Page `deals` in «Права доступу», group «Менеджер сервісу»: View = list and card, Edit = «Оновити з KeepinCRM». Defaults: Admin View and Edit, Manager View; the Director always passes. Roles saved before the page get the defaults (`DefaultsForSavedRoles`).

## Scenarios

- **SC-01** First import: every agreement becomes a deal with its lines; known clients linked by public id, unknown ones counted in `customerNotFound` with the KeepinCRM name kept.
- **SC-02** Repeat with no changes: `added 0, updated 0`, every deal `unchanged`, nothing written.
- **SC-03** An agreement moved to another stage and its lines changed: the deal is updated, lines replaced.
- **SC-04** KeepinCRM answers 500, times out, or the key is missing: 503, no deal changed, the key is not in the message.
- **SC-05** Second «Оновити» while one runs: 409 without calling KeepinCRM.
- **SC-06** An agreement with 600 lines: skipped with the reason; others saved.
- **SC-07** Manager opens «Угоди», searches «шви куртка», filters by a stage and a client; opens a card.
- **SC-08** A user without the page gets 403; a Manager pressing «Оновити з KeepinCRM» gets 403.

## HTTP

| Method, route | operationId | Access | Body / answer |
| --- | --- | --- | --- |
| GET `/api/deals?page&pageSize&search&stage&customerId` | `getDeals` | View | `DealsPageDto { items: DealSummaryDto[], page, pageSize, total }`; 400 invalid paging, search > 100, stage > 300, empty customer id |
| GET `/api/deals/{id}` | `getDeal` | View | `DealDetailDto` with `lines: DealLineDto[]`; 404 |
| POST `/api/deals/keepincrm-import` | `importDealsFromKeepinCrm` | Edit | `{ received, added, updated, unchanged, customerNotFound, skipped[] }`; 409 (R-06), 503 (R-06) |

Validators: `GetDealsValidator`, `GetDealValidator` (id not empty), Ukrainian messages. The import command has no input.

**Rate limit decision:** the import is an import/sync endpoint and names policy `HeavyOperation` (`RequireRateLimiting`); the two reads are cheap signed-in calls under the global soft limit ([rate limit rules](../../../standards/rate-limit-rules.md)).

**Idempotency decision:** the import is an upsert keyed by the KeepinCRM agreement id under a partial unique index (`KeepinCrmAgreementId` where not null): a repeat or a retry adds nothing and writes only changed deals (R-04). Two imports are serialized by the advisory lock (R-06); a racing copy that still gets past it is caught by the unique index and `Version` and answers 409, never 500. No `requestId` is needed: it creates no money, stock, numbered document or outside message ([idempotency rules](../../../standards/idempotency-rules.md)).

## Data (schema `deals`)

Migration `20261209144824_InitialDeals`; tables in [the database map](../../../architecture/data-model/deals.md).

- `Deals`: `Id uuid` (UUID v7) PK; `Title varchar(500)`; `CustomerPublicId uuid null` (client of Crm, no FK), `CustomerName`, `ResponsibleName`, `FunnelName`, `StageName`, `Result` (`varchar(300) null`); `Total numeric(18,2)`, `Currency varchar(3)`; `Comment text null`; `OpenedAt`, `ClosedAt null`, `CreatedAt`, `UpdatedAt`; `Version` (concurrency token); `KeepinCrmAgreementId bigint null` (unique where not null), `KeepinCrmUpdatedAt null`; generated `SearchText` over title and client name with a `gin_trgm_ops` index. Indexes (`OpenedAt` desc, `Id` desc), (`StageName`, `OpenedAt` desc), (`CustomerPublicId`, `OpenedAt` desc).
- `DealLines`: `Id uuid` PK; `DealId` FK → `Deals` (cascade); `Position`; `Title varchar(500)`; `Sku varchar(100) null`; `Quantity numeric(18,3)`, `Price`, `Total numeric(18,2)`. Index (`DealId`, `Position`).
- Rollout: the migration runs in the deploy before the API (new schema, nothing else changes); the import is pressed by hand. Rollback: revert the code; the schema stays and is ignored, or is dropped with `DROP SCHEMA deals CASCADE` when the module is abandoned.

## Design

| Layer | Path (under `src/Modules/Deals/`) | Responsibility | State |
| --- | --- | --- | --- |
| Domain | `Deals.Domain/Deals/Deal.cs`, `DealLine.cs`, `DealId.cs`, `DealErrors.cs`, `ValueObjects/` | aggregate and invariants (R-05) | done |
| Domain | `Deals.Domain/Deals/KeepinCrm/` | import and refresh from an agreement (R-02, R-04; D4) | done |
| Application | `Features/Deals/Commands/ImportDealsFromKeepinCrm/` (+ `Source/`) | R-01–R-06 | done |
| Application | `Features/Deals/Queries/{GetDeals,GetDeal}/` | R-07, R-08 | done |
| Infrastructure | `Persistence/`, `Migrations/` | schema `deals` | done |
| Infrastructure | `Integrations/KeepinCrm/`, `Adapters/Counterparties/KeepinCrmCustomerLookup.cs` | source on the shared page client, parser, options; client lookup through `ICustomerDirectory` (the lock is the shared `IKeepinCrmReadLock`, D7) | done |
| Api | `Endpoints/Deals/*`, `Access/DealsAccess.cs` | HTTP (R-09) | done |
| Identity | `AccessCatalog`: `deals` | R-09 | done |
| Hosts | `Host.Api` and `Host.Seed` register the module (seed: infrastructure only, for migrations) | composition | done |

## Tasks and evidence

- **TS-01** Domain: `DealTests` (import, refresh with and without changes, lines, invariants).
- **TS-02** Source: `KeepinCrmAgreementParserTests` (documented example, `items`, text numbers, missing fields, archived), `KeepinCrmAgreementHttpSourceTests` (paging, header, failed page, no key, page guard); the HTTP rules (error status without the key, network and JSON failure, 429 retry, pace) in the shared `KeepinCrmPageClientTests`.
- **TS-03** Import: `ImportDealsFromKeepinCrmHandlerTests` SC-01–SC-06, `KeepinCrmDealMapperTests`.
- **TS-04** Queries and validators: `DealQueriesTests` (order, paging, search, wildcards as text, filters, card, 404), `DealValidatorsTests`; contract and access `DealsContractTests` SC-08.
- **TS-05** Persistence on PostgreSQL: `DealsPersistenceTests` (migration on an empty database, upsert with line replacement, Cyrillic search, shared advisory lock).
- **TS-06** Architecture: `DealsDependencyTests`, module lists in the composition and dependency tests; endpoint snapshot; `openapi.json`.
- **Evidence 2026-12-09:** `dotnet test tests/UnitTests --filter UnitTests.Deals` 54 passed; `tests/ArchitectureTests` 141 passed; `tests/HostApiTests` 80 passed; `tests/IntegrationTests --filter DealsPersistenceTests` 3 passed on a local PostgreSQL 16. Not checked against the live KeepinCRM API (no key in the development environment): field names follow its public documentation and are read tolerantly (R-03).

## Open

- **Volume (not measured).** No live key in development, so the agreement count is unknown. Expected limits at 25 agreements a page and 80 requests a minute: about 4 000 agreements (160 pages, 2 minutes) fit the 2-minute exception for a staff-started operation ([quality targets](../../../architecture/overview/quality-targets.md)); about 10 000 (400 pages, 5 minutes) reach the 5-minute Cloud Run request timeout. The first real run's result line gives the count (`received`); if KeepinCRM holds more than about 4 000 agreements, move the import to a «Фонові задачі» step.
- No endpoint lists the stages for the admin filter yet; the frontend may take them from the loaded page.
- Done with [CP-001](../../counterparties/001-counterparties-module/README.md): `ICustomerDirectory` moved to Counterparties; only the adapter (now `Adapters/Counterparties`) changed.
