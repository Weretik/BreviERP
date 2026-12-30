# LEAD-003: a lead becomes a client

**Status:** backend implemented 2026-12-30; Admin in brevi-web. **Modules:** Crm (the lead), Counterparties (the client card). Extends [LEAD-001](../006-leads/README.md). Feature cards: [leads](../../../features/crm/leads.md), [clients](../../../features/counterparties/customers.md). Contract: [OpenAPI](../../../contracts/openapi.json).

## Why

Item 76 of the client's corrections table (2026-12-28, answers 2026-12-29): after the first purchase a manager turns the lead into a client by hand. Until now «Перенесено в CRM» was only a call result: it closed the lead and made no client card and no link.

## Rules

- **R-01 Who and what.** Anyone with `leads` edit turns any lead into a client, whatever its stage, owner or source, one at a time. The result is a client card only, no deal. A lead closed by the old «Перенесено в CRM» or «Відмова» is turned the same way; nothing is converted in bulk.
- **R-02 Matches.** Before it the person sees the cards that may already be this company, the surest first: the card that took this lead, the same KeepinCRM client, ЄДРПОУ/ІПН, phone (the last nine digits), e-mail (case ignored), company name (as other name lookups: case, quotes and legal form ignored). Merged cards are not shown; a card not in use is shown and cannot be chosen. Nothing is chosen automatically.
- **R-03 One lead, one card.** A lead is converted once. The card remembers the lead as an external identity (`brevi`/`lead`/id), unique over all cards. A repeat with the same `requestId` returns the first result; another attempt is 409 naming the client.
- **R-04 No second card.** A new card is refused (409) when a card has the same ЄДРПОУ, KeepinCRM client or lead: that card must be chosen. When only the phone, e-mail or name is the same, a new card needs `confirmNew`. The server checks again on saving, not only the window.
- **R-05 What the card gets.** A new card: organization, the lead's company, the ЄДРПОУ when given. Either card gets one contact with the lead's phones and e-mails that it does not have yet. Names, codes and contacts of an existing card are never replaced. The card's history says that the lead was accepted.
- **R-06 Responsible.** The lead keeps its manager. A lead without one needs a manager chosen at conversion (400 otherwise), who becomes the lead's owner. The card takes the lead's manager only when it has no responsible (D-1).
- **R-07 KeepinCRM.** A card made from a KeepinCRM lead keeps `keepincrm`/`lead`/id, not `keepincrm`/`client`: otherwise the client sync, which reads only non-leads, would mark it not used. When KeepinCRM turns that lead into a client, the sync links the same card instead of creating one.
- **R-08 The lead afterwards.** The lead stays with its calls and note, stage `Client`, no next contact, with a link to the client, the date and who did it. It leaves «Мої», «Вільні» and «Мій день». It cannot be called, given, taken or released.
- **R-09 History in the client card.** The client card lists its converted leads with calls and note, and its tasks include the tasks of these leads, also after the card is merged. Tasks are neither copied nor changed, so nothing doubles.
- **R-10 Statistics.** «Клієнти» of a manager counts distinct leads that got a `Client` call result or were converted by that manager in the period; a lead with both counts once.

## Temporary decisions (the client has not answered yet)

| ID | Decision | Where it changes |
| --- | --- | --- |
| D-1 | A responsible already on the card stays; an empty one takes the lead's manager | `Customer.KeepsResponsibleOverLead`, one condition |
| D-2 | Old «Перенесено в CRM» marks stay as they are; each can be converted by hand once | No data change was made |
| D-3 | The call result «Перенесено в CRM» stays and only closes the lead | «Довідники» can switch it off |

## API

| Endpoint | Operation id | Access | Repeat | Rate limit |
| --- | --- | --- | --- | --- |
| `GET /api/crm/leads/{id}/client-matches?taxCode=` | `getCrmLeadClientMatches` | `leads` view | read | global (signed-in, cheap) |
| `POST /api/crm/leads/{id}/convert` | `convertCrmLead` | `leads` edit | `requestId` + hash, row lock on the lead | global |
| `GET /api/crm/leads/by-customer/{customerId}` | `getCrmLeadsByCustomer` | `leads` view | read | global |

## Load, privacy and cost

A manual action, a few a day; the [quality targets](../../../architecture/overview/quality-targets.md) for reads (P95 1 s) and writes (P95 2 s) apply, no value is measured before the release. The matches read all client names, as other name lookups do, so the window waits for a pause in typing. No new personal data: the phones and e-mails of the lead are copied to the client card. The conversion is written to «Журнал дій» and to the history of the card. No new service or paid call.

## Transaction

Crm and Counterparties have separate DbContexts, so there is no common transaction. Convert locks the lead row, asks Counterparties to accept the lead, then saves the lead. If the last step fails, the card already holds the lead's identity: the next attempt finds that card and finishes with it, so no second card appears. Counterparties also locks the lead identity, and its journal is keyed by `requestId`.

## Data

`crm."Leads"` gets nullable `ConvertedCustomerId`, `ConvertedCustomerPublicId` (indexed), `ConvertedCustomerName`, `ConvertedAt`, `ConvertedByUserId`, `ConvertedByName`, `ConversionRequestId` (unique), `ConversionRequestHash`, with an all-or-none check. The previous release ignores them. Counterparties needs no migration.

## Scenarios

| ID | Given | When | Then |
| --- | --- | --- | --- |
| SC-01 | An owned lead with a call and an open task, no matches | Convert | A new card with the lead's phone and e-mail and the same manager; the task and the call are in the card; the lead links to it |
| SC-02 | A card with the lead's phone | Convert without a choice; with `confirmNew`; with that card | 409; a new card; the lead linked, no second card |
| SC-03 | A card with the ЄДРПОУ | Convert as new with `confirmNew` | 409, the card must be chosen |
| SC-04 | A converted lead | The same `requestId`; the same id with other data; another request | The same result; 409; 409 naming the client; one card and one task in all cases |
| SC-05 | A free lead | Convert without and with a manager | 400; converted, the manager owns the lead and the new card |
| SC-06 | A card with its own responsible; a card without one | Give a lead to each | The responsible stays; the lead's manager is set |
| SC-07 | The card accepted the lead, saving the lead failed | Convert again | The same card, no duplicate |
| SC-08 | A card made from KeepinCRM lead 7 | The sync brings client 7 | The same card is linked |
| SC-09 | A converted lead | Call, assign, release | Refused; it is not in «Мої», «Вільні» or «Мій день» |
| SC-10 | A card merged into another | Open the leads and tasks of the surviving card | Both are there |

Evidence: `tests/UnitTests/Crm/Leads/Conversion/` (rules, contacts), `tests/UnitTests/Counterparties/Customers/Leads/` (what the card takes, SC-06), `KeepinCrmClientSyncTests` (SC-08), `tests/IntegrationTests/Crm/LeadConversion/` (SC-01…SC-05, SC-07, SC-09, SC-10 over PostgreSQL), `tests/IntegrationTests/Counterparties/Customers/Leads/` (matches by every reason, one card under a race, merge).
