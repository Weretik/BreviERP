# ADR-0022: Deals «Угоди» are a module of their own, filled by a removable KeepinCRM import

- Status: accepted
- Date: 2026-12-09 (owner accepted the plan: «давай всем да»)
- Owner: Виталий (project owner)

## Context

Brevi is leaving KeepinCRM. Clients already moved to Crm («Клієнти»); deals (KeepinCRM agreements: client, stage, funnel, responsible, total, result, lines) live only in KeepinCRM and must stay available to managers when it is switched off. Crm already owns clients, КП, leads, manager tasks, site requests and embroidery prices. KeepinCRM allows 100 API requests a minute per key, shared with the client and supplier syncs.

## Alternatives considered

- Deals inside Crm: rejected. Crm is the largest module; deals will grow their own rules (stages, lines, links to КП and orders), and a separate schema keeps their data and migrations apart.
- Keep deals only in KeepinCRM or export them once to a file: rejected; managers need to search and open them in Brevi next to the client.
- Read each deal's card (`GET /agreements/{id}`) for full lines: rejected; thousands of extra requests under the shared limit for little gain.

## Decision

- New module **Deals** (`Deals.Api`, `.Application`, `.Contracts`, `.Domain`, `.Infrastructure`), schema `deals`, aggregate `Deal` → `DealLine` ([DEAL-001](../../specs/deals/001-deals-from-keepincrm/README.md)).
- Deals links a deal to its client by the client's public id, found through `Crm.Contracts` `ICustomerDirectory` in one batch per import. No foreign key across schemas; the client's name is saved with the deal. Deals → Crm is a new arrow downstream; Crm does not know Deals, so the module graph stays without cycles ([ADR-0019](0019-module-graph-without-cycles.md)). Since clients moved to the module Counterparties ([ADR-0023](0023-counterparties-module.md)), the directory is `Counterparties.Contracts` `ICustomerDirectory` and the arrow is Deals → Counterparties.
- KeepinCRM is read only in `Deals.Infrastructure/Integrations/KeepinCrm` (anti-corruption layer, [ADR-0014](0014-external-data-through-integrations.md)) with the existing `KeepinCrm` settings and secret. Everything KeepinCRM-specific sits in `KeepinCrm/` folders and is removed in one change when KeepinCRM is switched off; deals stay.
- The import is a manual admin command (`POST /api/deals/keepincrm-import`, `HeavyOperation`): an upsert by agreement id under a unique index, one at a time under a PostgreSQL advisory lock, one `SaveChanges`.
- Deals are read-only in Brevi for now.

## Consequences

- One more schema and migration history (`deals.__EFMigrationsHistory`); the deploy runs its migration with the others.
- The import runs inside an API request and paces itself below the KeepinCRM limit; a large account may approach the Cloud Run request timeout, in which case it moves to a «Фонові задачі» task ([ADR-0010](0010-scheduler-tick-for-background-tasks.md)) without changing the handler.
- When clients move to another module, only the adapter `Adapters/Crm/KeepinCrmCustomerLookup` changes.

## Sources and checks

- `src/Modules/Deals/`, `src/Modules/Identity/.../AccessCatalog.cs` (`deals`).
- Tests: `tests/UnitTests/Deals/`, `tests/IntegrationTests/Deals/DealsPersistenceTests.cs`, `tests/ArchitectureTests/Modules/Office/DealsDependencyTests.cs`.
