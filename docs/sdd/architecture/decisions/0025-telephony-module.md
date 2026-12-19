# ADR-0025: Calls «Дзвінки» are a module of their own, fed by the Binotel webhook and a background task

- Status: accepted
- Date: 2026-12-13 (client correction 45 item 2, owner asked for the full cycle)
- Owner: Виталий (project owner)

## Context

The shop's phone lines are on Binotel, a cloud PBX. The client wants the history of incoming, outgoing and missed calls in the client card, for the whole period, with the manager, the result and the recording, and new calls without pressing anything. Binotel offers a REST API (POST JSON with key and secret; call lists at most 24 hours per request; recording links on demand) and a webhook «API CALL COMPLETED» after every call, without a signature. Brevi runs on Cloud Run, scales to zero, and does periodic work only through the Cloud Scheduler tick and the `brevierp-tasks` job ([ADR-0010](0010-scheduler-tick-for-background-tasks.md)); no message bus.

## Alternatives considered

- Calls inside Counterparties or Crm: rejected. Calls come from an outside system with its own failures and pace, many calls belong to no client yet, and their data and migrations would grow a module that owns other things.
- Store the client id on every call when it arrives: rejected. A phone added to a contact later, a merge of two clients or a number shared by two clients would need rewriting calls; matching by the number when the card is read needs none.
- Only the webhook: rejected; the history and lost webhooks need the API. Only polling the API: rejected; calls would show late and the API would be read every few minutes for nothing.
- Store recording links: rejected; Binotel's links expire.

## Decision

- New module **Telephony** (`Telephony.Api`, `.Application`, `.Contracts`, `.Domain`, `.Infrastructure`), schema `telephony`, aggregates `Call`, `InternalLine`, `CallSync` ([TEL-001](../../specs/telephony/001-binotel-call-history/README.md)).
- Binotel is read only in `Telephony.Infrastructure/Integrations/Binotel` (anti-corruption layer, [ADR-0014](0014-external-data-through-integrations.md)); the webhook endpoint maps Binotel's fields to the module's own command.
- A call keeps the outside number and its match key (last 9 digits). The client card asks `Counterparties.Contracts` `ICustomerDirectory.FindPhoneNumbersAsync` for the client's phones and shows matching calls. Staff names for the internal number mapping come from `Identity.Contracts` `IStaffDirectory`. Telephony → Counterparties and Telephony → Identity are new arrows downstream; nobody references Telephony, so the module graph stays without cycles ([ADR-0019](0019-module-graph-without-cycles.md)).
- New calls: the anonymous webhook `POST /api/telephony/binotel/webhook/{token}` with a secret token in the path. Lost webhooks and the history: the background task `binotel-calls` of «Фонові задачі», in 24-hour windows, one save per batch, cursors in `CallSync`. Both upsert by Binotel's `generalCallID` under a unique index.
- Secrets `binotel-key`, `binotel-secret`, `binotel-webhook-token` in Secret Manager, attached by the deploy only when they exist; without them the module is off and the deploy still succeeds.

## Consequences

- One more schema and migration history (`telephony.__EFMigrationsHistory`).
- The webhook URL holds the token, so it appears in request logs of the project; rotating the secret means changing the URL in Binotel.
- Calls are matched to clients by number only: two clients with the same phone both show the call; a call from an unknown number is stored and shows once the number is added to a contact.
- A second telephony provider would be another integration folder feeding the same `Call` aggregate.

## Sources and checks

- `src/Modules/Telephony/`, `src/Modules/Identity/.../AccessCatalog.cs` (`calls`, `telephony-settings`), `ScheduledTaskCatalog` (`binotel-calls`).
- Tests: `tests/UnitTests/Telephony/`, `tests/ArchitectureTests/Modules/Office/ClientCard/TelephonyDependencyTests.cs`.
