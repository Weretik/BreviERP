# ADR-0028: E-mail letters «Листування» are a module of their own that reads Gmail in the background

- Status: accepted
- Date: 2026-12-30 (client correction 77; owner decision 2026-12-28)
- Owner: Виталий (project owner)

## Context

The client wants the letters of two managers' work Gmail in the card of a lead or client, matched by e-mail address, up to two years back. Crm already sends КП through Gmail with a send-only grant. A lead may become a client, clients are merged, one address may belong to two companies, and many letters belong to nobody. Brevi scales to zero and does periodic work only through the scheduler tick ([ADR-0010](0010-scheduler-tick-for-background-tasks.md)).

## Alternatives considered

- Inside Crm, next to sending КП: rejected by the owner. Letters belong to clients (Counterparties) as much as to leads (Crm) and come from an outside system with its own failures.
- Save the card on every letter when it arrives: rejected. A new contact address, a merge or a conversion would need rewriting letters. Only a person's choice is saved.
- Gmail push notifications (`users.watch` with Pub/Sub): rejected. Pub/Sub is not used in Brevi, a watch must be renewed weekly, and letters 15 minutes late are fine here.
- IMAP: rejected. It needs the full `mail.google.com` scope; the API has a read-only one.
- Save HTML bodies and files: rejected. HTML needs sanitising and loads remote content; files would copy the mailbox into our storage.

## Decision

- New module **Correspondence** (`Api`, `Application`, `Contracts`, `Domain`, `Infrastructure`), schema `correspondence`, aggregates `Mailbox` and `Letter` ([MAIL-001](../../specs/correspondence/001-client-lead-letters/README.md)).
- Gmail is read only in `Correspondence.Infrastructure/Integrations/Gmail` ([ADR-0014](0014-external-data-through-integrations.md)); addresses and HTML are parsed by MimeKitLite.
- Cards are found at read time through two new contracts: `Counterparties.Contracts` `ICustomerEmailDirectory` and `Crm.Contracts` `ILeadEmailDirectory`. The name of a mailbox owner comes from `Identity.Contracts` `IStaffDirectory`. Correspondence → Counterparties, Crm, Identity and ActivityLog are new arrows; nobody references Correspondence, so there is no cycle ([ADR-0019](0019-module-graph-without-cycles.md)).
- `LeadId` moves to the shared kernel, because a letter attached by hand stores it ([ADR-0020](0020-shared-kernel-ids-across-modules.md)).
- Reading has its own consent (`gmail.readonly`) and token, with the OAuth client that sends КП.
- The background task `gmail-letters` reads new letters and the history in portions and continues where it stopped.

## Consequences

- One more schema, migration history and outbox.
- Brevi keeps the text of all letters of a connected mailbox, including those of no client; only the mailbox owner can see these.
- An address known to nobody costs one lookup per list, never a rewrite.
- `gmail.readonly` is a restricted scope: with an unverified Google app the owner of the mailbox sees Google's warning once, and the app is limited to 100 users.
- Another mail provider would be another integration folder that feeds the same `Letter`.

## Sources and checks

- `src/Modules/Correspondence/`, `AccessCatalog` (`correspondence`, `unsorted-letters`), `ScheduledTaskCatalog` (`gmail-letters`).
- Tests: `tests/UnitTests/Correspondence/`, `tests/ArchitectureTests/Modules/Office/ClientCard/CorrespondenceDependencyTests.cs`.
