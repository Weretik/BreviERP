# Client debts from the start date («Взаєморозрахунки»)

The client card block «Взаєморозрахунки» counts the client's debt only from «Дата початку обліку боргів клієнтів», which the director sets with «Дата початку обліку» in that block of any client card: deals in UAH opened on that Kyiv day or later (never failed ones), minus the client's active UAH payments of both ledgers from that day (refunds taken off), plus the client's «Початковий залишок» on that date. Deals before the date are left out and shown apart, so old KeepinCRM deals that were paid before Brevi kept the money no longer look like debts; a real old debt is entered once as the opening balance. Without a date nothing is cut and no opening balance counts. Page key `receivables-settings` (View, Edit; no defaults: only the director); the card's settlement is read with `counterparties`. [SDD](../../specs/accounting/002-customer-receivables-start/README.md), [contract](../../contracts/openapi.json), [tables](../../architecture/data-model/accounting.md). Payments of clients merged into the card count too (CP-004 R-06).

## Code structure

```text
src/Modules/Accounting/
  Accounting.Domain/Accounting.Domain/Receivables/   # ReceivablesPolicy (one row, start date, version), CustomerOpeningBalance (per client, kopecks, comment, version), typed ids
  Accounting.Contracts/Accounting.Contracts/Receivables/ICustomerDealTotals.cs  # port: deal sums of a client, implemented by Deals (ADR-0019)
  Accounting.Application/Accounting.Application/Features/Receivables/
    Commands/{SetReceivablesStartDate,SetCustomerOpeningBalance}/  # set under the version, 0 removes the balance
    Queries/{GetReceivablesPolicy,GetCustomerSettlement}/          # projections; CustomerSettlementMath is the formula
    Shared/            # responses, ReceivablesReads
  Accounting.Infrastructure/Accounting.Infrastructure/Persistence/Configurations/Receivables/  # tables ReceivablesPolicies, CustomerOpeningBalances
  Accounting.Api/Accounting.Api/
    Access/ReceivablesAccess.cs
    Endpoints/Receivables/  # api/accounting/receivables: GET|PUT policy, GET customers/{id}/settlement, PUT customers/{id}/opening-balance
src/Modules/Deals/
  Deals.Application/Deals.Application/Features/Deals/Queries/GetCustomerDealTotals/  # counted and left-out deal sums of a client
  Deals.Application/Deals.Application/Features/Deals/Queries/Shared/                 # DealCustomerFilter (same client match as «Угоди»), DealPeriod
  Deals.Infrastructure/Deals.Infrastructure/Adapters/Accounting/CustomerDealTotalsReader.cs  # implements ICustomerDealTotals
```

## Tests

`tests/UnitTests/Accounting/Receivables/` (policy, opening balance, settlement SC-01–SC-06), `tests/UnitTests/Deals/Application/CustomerDealTotalsTests.cs`, `tests/UnitTests/Accounting/AccountingContractTests.cs`, the endpoint snapshot in `tests/HostApiTests`.
