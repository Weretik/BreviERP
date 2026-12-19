# ADR-0027: «Відправки» are a module of their own; Nova Poshta statuses are read by a background task

- Status: accepted
- Date: 2026-12-19 (client acceptance correction 10, owner asked for the full cycle)
- Owner: Виталий (project owner)

## Context

Brevi sends finished orders to clients by Nova Poshta. The client wants a tab «Відправки» in the client card with the client's delivery addresses and the Nova Poshta waybills (ТТН) with their status. Nova Poshta offers API 2.0 (POST JSON with an API key; `TrackingDocument.getStatusDocuments` gives the status of up to 100 waybills, the full status when the recipient's phone is sent with the number). Nova Poshta has no webhook for status changes. Brevi runs on Cloud Run, scales to zero, and does periodic work only through the Cloud Scheduler tick and the `brevierp-tasks` job ([ADR-0010](0010-scheduler-tick-for-background-tasks.md)); no message bus.

## Alternatives considered

- Addresses and waybills inside Counterparties: rejected. They talk to an outside system with its own failures and pace, have a background task and grow independently of clients; Counterparties would take a dependency on a carrier.
- Waybills inside Production (next to production orders): rejected for now; the client has not said that every shipment belongs to an order, and a waybill without an order must be possible. A link can be added later (SHP-001 D5).
- A reference from the shipment to the address row: rejected. A changed or removed address would change where an old parcel «went»; the shipment keeps a copy of the address.
- Creating waybills from Brevi: rejected for this version. It needs sender data, cargo description, payment rules and the client's answers; reading statuses covers the request.
- Polling Nova Poshta from the browser or on every card open: rejected; the key must stay on the server and the API would be read for nothing.

## Decision

- New module **Shipping** (`Shipping.Api`, `.Application`, `.Contracts`, `.Domain`, `.Infrastructure`), schema `shipping`, aggregates `AddressBook` (→ `DeliveryAddress`), `Shipment` and `TrackingSync` ([SHP-001](../../specs/shipping/001-customer-shipments/README.md)).
- Clients are read through `Counterparties.Contracts` `ICustomerDirectory` (internal id, active client by public id) from `Infrastructure/Adapters/Counterparties`; the module stores the internal `CustomerId` from the shared kernel without a foreign key, and implements the Counterparties port `ICustomerUsageSource` so the KeepinCRM client sync hides a client in use instead of deleting it ([ADR-0019](0019-module-graph-without-cycles.md)). Shipping → Counterparties is a new arrow downstream; nobody references Shipping.
- Nova Poshta is read only in `Shipping.Infrastructure/Integrations/NovaPoshta` (anti-corruption layer, [ADR-0014](0014-external-data-through-integrations.md)): status codes become the module's own `TrackingState`.
- Statuses: «Оновити статус» for one shipment and the background task `nova-poshta-tracking` of «Фонові задачі» (hourly, unfinished shipments of the last 60 days, 100 per request, one save, last run on `TrackingSync`).
- The key `nova-poshta-api-key` in Secret Manager, attached by the deploy only when it exists; without it addresses and waybills work, statuses are off, the deploy still succeeds.
- Changes reach «Журнал дій» as domain events through the module's outbox ([ADR-0016](0016-domain-events-to-activity-log.md)).

## Consequences

- One more schema, migration history (`shipping.__EFMigrationsHistory`) and outbox.
- A status is at most an hour old unless «Оновити статус» is pressed; a parcel older than 60 days that never became final stops being asked about.
- Another carrier (Ukrposhta, Meest) would be another integration folder and another kind on the same `Shipment`; creating waybills from Brevi would be a new use case behind the same integration.
- A link to a production order or a deal is a nullable column and a port of the module that owns the order or deal.

## Sources and checks

- `src/Modules/Shipping/`, `src/Modules/Identity/.../AccessCatalog.cs` (`shipments`, `nova-poshta-settings`), `ScheduledTaskCatalog` (`nova-poshta-tracking`), `deploy-cloudrun.yml` («Find Nova Poshta secret»).
- Tests: `tests/UnitTests/Shipping/`, `tests/ArchitectureTests/Modules/Office/ClientCard/ShippingDependencyTests.cs`.
