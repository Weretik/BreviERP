# REC-001 — Client debts from the start date («Взаєморозрахунки»)

**Status:** backend implemented 2026-12-20 (plan, variant Б, approved by the owner the same day); Admin in brevi-web. **Module:** Accounting (schema `accounting`), with a port implemented by Deals. **Asked by:** the owner for Юлія (director), 2026-12-20.

The client card block «Взаєморозрахунки» compared every deal of the client ever made (KeepinCRM imports included) with the payments in «Бухгалтерія». Old deals were paid before Brevi kept the money, so the card said «Клієнт нам винен» for debts that do not exist. Debts now count only from a start date that the director sets; a real debt from before that date is entered once as the client's opening balance.

Decided with the owner 2026-12-20: one start date for the whole system, set by Юлія with «Дата початку обліку» in the «Взаєморозрахунки» block of any client card (the «Бухгалтерія» section has no settings page), with no date fixed in code; nothing before the date counts (archived deals get no special rule); only the role «Директор» changes the date and the opening balances.

## Rules

- **R-01 (start date):** one setting «Дата початку обліку боргів клієнтів» (`ReceivablesPolicy.StartDate`, a Kyiv calendar day). Empty until the director sets it; then it can be changed or cleared. Who and when changed it are stored.
- **R-02 (remainder):** `Залишок = opening balance + deals − paid`, in UAH:
  - deals: the client's deals in UAH opened on the start date or later (Kyiv day), except deals whose result is «Неуспішна» (`failed`);
  - paid: the client's active operations in «Бухгалтерія» (both ledgers) in UAH dated on the start date or later, income minus expense (refunds);
  - opening balance: R-04, zero when not entered.
  Without a start date nothing is cut and there is no opening balance: the card counts as before, minus failed deals, and says the date is not set.
- **R-03 (left out):** the card shows how many deals in UAH opened before the start date were left out and their sum («Угоди до 01.01.2027 у розрахунок не входять: 2 на 12 628,50 ₴»). Deals and operations themselves never change.
- **R-04 (opening balance):** one per client (`CustomerOpeningBalance`): kopecks, positive = the client owes Brevi, negative = Brevi owes the client; an optional comment up to 500 characters; who and when entered it. Setting 0 removes it. It is counted only while a start date is set and is shown as «Початковий залишок на <date>».
- **R-05 (access):** new page key `receivables-settings` «Борги клієнтів: дата початку і початкові залишки» in the group «Бухгалтерія», action View + Edit, no defaults: only the director (who always has every right) until someone grants it. Reading the settlement of a client needs the client card's `counterparties` view. Reading the start date needs `receivables-settings` or `counterparties` view.
- **R-06 (concurrency and repeats):** both writes are a set of a value with the record `Version` (409 on a stale version); repeating the same value changes nothing. They create no money or document, so no `requestId` ([idempotency rules](../../../standards/idempotency-rules.md)). Cheap signed-in calls: global soft rate limit.
- **R-07 (reading, CQRS):** `GetCustomerSettlement` reads projections with `AsNoTracking` (policy, the client's opening balance, summed operations) and the deal sums through the port `ICustomerDealTotals` (Accounting.Contracts), implemented by Deals with the same client match as «Угоди» (merged clients and KeepinCRM names, CARD-001 R-04).

## Scenarios

- **SC-01 / R-02:** start date 01.01.2027, a deal of 01.12.2026 for 12 628,50 ₴ and no payments: remainder 0, «Заборгованості немає», the left-out line shows 1 deal on 12 628,50 ₴.
- **SC-02 / R-02:** a deal opened on the start date itself counts; a payment dated the day before does not.
- **SC-03 / R-02:** a failed deal never counts, with or without the date.
- **SC-04 / R-04:** opening balance +5 000 ₴ and a new deal 3 000 ₴ paid 1 000 ₴: remainder 7 000 ₴.
- **SC-05 / R-04:** opening balance −2 000 ₴ (overpayment) and no deals: «Ми винні клієнту 2 000,00 ₴».
- **SC-06 / R-02:** no start date: every deal except failed counts; the opening balance is not counted.
- **SC-07 / R-05:** a manager reads the card's settlement; changing the date or an opening balance is 403 for a manager and works for the director.
- **SC-08 / R-06:** saving with an old version is 409; saving the same value again keeps the version.

## Design

DDD: two new aggregate roots in Accounting, `Domain/Receivables/`.

- `ReceivablesPolicy` (root, typed id `ReceivablesPolicyId`, one row with the fixed id `Single`): `StartDate` (DateOnly?), `ChangedBy`, `ChangedAt`, `Version`. `Create(now)` returns an empty policy; `SetStartDate(date, by, now)` → `DomainResult<bool>` (date between 2020-01-01 and 2100-12-31).
- `CustomerOpeningBalance` (root, typed id `CustomerOpeningBalanceId`): `CustomerPublicId` (Guid, no FK: the client lives in Counterparties), `AmountMinor`, `Comment`, `EnteredBy`, `EnteredAt`, `Version`. `Create(...)` → `DomainResult` (not zero, `MoneyMinor` range, comment length); `Change(amount, comment, by, now)` → `DomainResult<bool>`.
- Application `Features/Receivables/`:
  - `Commands/SetReceivablesStartDate/`, `Commands/SetCustomerOpeningBalance/` (command, handler, FluentValidation validator with Ukrainian messages); 0 deletes the opening balance.
  - `Queries/GetReceivablesPolicy/`, `Queries/GetCustomerSettlement/` (projection; formula in `CustomerSettlementMath`, pure and unit-tested).
- Contracts: `Accounting.Contracts/Receivables/ICustomerDealTotals` + `CustomerDealTotals` (counted and left-out count and sum). Deals implements it in `Deals.Infrastructure/Contracts/Receivables/` through its query `GetCustomerDealTotals` (Application). New edge Deals → Accounting.Contracts; Accounting does not reference Deals, so no cycle (ADR-0019).
- Infrastructure: tables `accounting.ReceivablesPolicies` and `accounting.CustomerOpeningBalances` (unique `CustomerPublicId`), migration `AddReceivablesStartAndOpeningBalances` (additive; rollback: its `Down`).
- Api: group `api/accounting/receivables`: `GET policy`, `PUT policy`, `GET customers/{customerId}/settlement`, `PUT customers/{customerId}/opening-balance`.
- Admin (brevi-web): the card's «Взаєморозрахунки» reads the settlement from the API; the director sees the buttons «Дата початку обліку» (one date for all clients) and, once a date is set, «Початковий борг» (drawers). Page key `receivables-settings` on «Права доступу».

## Tasks

- **TS-01:** tests first: domain rules, settlement math SC-01–SC-06, validators, Deals totals handler, endpoint snapshot and access.
- **TS-02:** domain, application, port, infrastructure, migration, endpoints, access catalog, OpenAPI.
- **TS-03:** Admin in brevi-web after `contracts:sync`, tests first.
- **TS-04:** one audit at the end (backend and frontend separately); system, module, feature and database maps and this card updated.

## Owner steps after merge

Sync fork brevi-api (runs the migration), Retry build of the admin. Юлія sets the start date with «Дата початку обліку» in any client card's «Взаєморозрахунки» and enters real old debts in the client cards.

## Evidence (2026-12-20)

- Unit: `dotnet test tests/UnitTests/UnitTests.csproj --filter "FullyQualifiedName~UnitTests.Accounting|FullyQualifiedName~UnitTests.Deals|FullyQualifiedName~UnitTests.Identity"` — 289 passed (`Accounting/Receivables/`: SC-01–SC-08, domain rules, validators; `Deals/Application/CustomerDealTotalsTests`).
- Architecture: 169 passed (new edge Deals.Infrastructure → Accounting.Contracts added to the Deals allow-list). Host API: endpoint snapshot, rate limits, access and OpenAPI rules green; `openapi.json` regenerated; `python3 tools/docs/check_module_maps.py` clean.

## Final audit (2026-12-20)

- Aggregates: `ReceivablesPolicy` and `CustomerOpeningBalance` are roots (`IAggregateRoot`), changed only through their methods, rules checked in the root, created by `Create` returning `DomainResult`; typed ids (`ReceivablesPolicyId`, `CustomerOpeningBalanceId`).
- CQRS: the settlement and the policy are read as projections without tracking; commands load only their own row.
- Boundaries: Accounting declares `ICustomerDealTotals` in its Contracts, Deals implements it (ADR-0019, no cycle); the client filter of «Угоди» moved to `Queries/Shared/DealCustomerFilter` so both reads match a client the same way.
- Folders: every touched folder holds at most six files; FluentValidation messages in Ukrainian; one type per file except the port and its record.
