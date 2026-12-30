# DEAL-004 — «Дата передоплати» of a deal and «Продажі за місяць»

**Status:** implemented 2026-12-30 (branch `feat/manager-payroll-monthly-sales`). **Module:** Deals. **Source:** client corrections 78 and 79 (the client's answers of 2026-12-29, owner decisions of 2026-12-28 and 2026-12-30). **Frontend:** brevi-web, deal form and block «Продажі за місяць» of «Робочий стіл», same branch name. **Consumer:** [MPAY-001](../../manager-payroll/001-manager-payroll/README.md).

## Why

The managers' salary and the monthly sales use one rule for which deals count: a deal counts when a prepayment was received, in the month it was opened, with the sum without the retro bonus. Until now a deal said nothing about the prepayment, and the sales of a month were counted by hand in a sheet.

## Decisions

- **D1 A field of the deal.** «Дата передоплати» (`prepaidOn`, a Kyiv calendar day) is typed in the deal. It is not taken from «Бухгалтерія»: operations there are linked to a client, not to a deal. Empty means no prepayment, so deals saved before this change do not count until someone fills it in.
- **D2 The month is the month of the opening date.** The client: «за замовчуванням дата відкриття для обліку продажів відповідає даті зарахування передоплати», and it may be moved by hand to an earlier or later month. So when the prepayment is marked for the first time and no opening date is sent, the deal's opening date becomes the prepayment day; the admin's form shows that default and lets the person change it. Later changes of the prepayment never move the opening date. Moving the opening date moves the deal from one month to the other; it is one row, so it is never counted twice.
- **D3 One rule, one place.** `DealSaleRule` (Domain) answers why a deal does not count, or null when it does. «Продажі за місяць» and `IDealSalesReader` (the salary) both use it.
- **D4 A failed deal never counts**, even prepaid (temporary, to be confirmed by the client). An open, closed or archived deal counts, partly or fully paid.
- **D5 No own page.** The block belongs to «Угоди» (`access:deals`, View): managers and the director see the sales of every manager. Salaries are not shown there.

## Rules

- **R-01 Field.** `prepaidOn` is optional, not after today (Kyiv; 400 «Дата передоплати не може бути в майбутньому.»). It is saved by «Нова угода» and «Редагувати» and read in the card and the list. KeepinCRM has no such field: an import never sets or clears it. An edit of an imported deal detaches it from KeepinCRM as any other edit does (DEAL-002 D4).
- **R-02 Default opening date.** Without `openedAt`: a new deal opens on the prepayment day, else now; an edit that marks the prepayment for the first time moves the opening date to that day, else keeps the saved one. A sent `openedAt` always wins.
- **R-03 A sale.** A deal is a sale when it has `prepaidOn`, its result is not `failed` and its currency is UAH. The sum is the net sum: total − retro bonus. Additional payments are not separate sales: one deal is counted once.
- **R-04 Month.** Kyiv calendar month of `openedAt`.
- **R-05 «Продажі за місяць».** `GET /api/deals/sales?month=yyyy-MM`: the twelve months of that year (sum and count per manager), the managers, and the sales of the month, newest first: id, opening day, title, client, responsible, stage, net sum. The total and count of every figure come from the same rows. `withoutPrepayment` says how many deals of the month are left out only because no prepayment is marked.
- **R-06 Managers.** Active employees with the role Manager (also with no sales) and anyone else who has a sale in the year. A KeepinCRM deal that carries only a name belongs to the employee the name matches (DEAL-003 D3); otherwise it goes to «Без відповідального» (`userId` null).
- **R-07 Contract for the salary.** `Deals.Contracts` `IDealSalesReader.ReadMonthAsync(year, month)`: every deal opened in the month with its sums, responsible and the reason it does not count, or null.

## Scenarios

- **SC-01** A deal of 100 000 with retro bonus 10 000 prepaid on 03.12 and opened 03.12: December shows 90 000, one deal.
- **SC-02** A deal without `prepaidOn` is not in the month; `withoutPrepayment` is 1.
- **SC-03** An existing deal opened 28.11 gets prepaid 03.12 without an opening date sent: it opens 03.12 and is in December. The manager types 28.11 back: it is in November only.
- **SC-04** A failed prepaid deal is not a sale.
- **SC-05** A deal opened 30.11 at 22:30 UTC (01.12 in Kyiv) is a December sale.
- **SC-06** KeepinCRM refreshes other deals: `prepaidOn` of a deal is not touched.

## HTTP

| Method, route | operationId | Access | Answer |
| --- | --- | --- | --- |
| POST `/api/deals`, PUT `/api/deals/{id}` | `createDeal`, `editDeal` | `deals` Create, Edit | body and card gain `prepaidOn` (date or null) |
| GET `/api/deals/sales?month` | `getMonthSales` | `deals` View | `MonthSalesDto`; 400 for a bad month |

**Rate limit decision:** a signed-in read of one year of an indexed table; the global soft limit is enough. **Idempotency decision:** create keeps its `requestId`; the edit is repeatable under the version check.

## Data

`deals.Deals` gains `PrepaidOn date null` and the index `OpenedAt` filtered by `"PrepaidOn" IS NOT NULL` (the sales of a year). Migration `AddDealPrepayment`: one nullable column, compatible with the previous release; rollback drops it. Existing rows stay empty.

## Design

| Layer | Path (under `src/Modules/Deals/`) | Responsibility |
| --- | --- | --- |
| Domain | `Deals/Deal.Editing.cs`, `Sales/{DealSaleRule,DealSaleExclusion}.cs` | R-01, R-03 |
| Application | `Features/Deals/Commands/Shared/` | R-01, R-02 |
| Application | `Features/Sales/Queries/{GetMonthSales,GetMonthDeals}/`, `Features/Sales/Shared/` | R-04–R-07 |
| Contracts | `Sales/IDealSalesReader.cs` | R-07 |
| Infrastructure | `Contracts/Sales/DealSalesReader.cs`, migration | R-07, Data |
| Api | `Endpoints/Sales/GetMonthSales/` | R-05 |

The kernel type `DealId` moved to `BuildingBlocks.Domain/Identifiers/Orders` ([ADR-0020](../../../architecture/decisions/0020-shared-kernel-ids-across-modules.md)): the salary module stores it.

## Tasks and evidence

- **TS-01** Domain `DealSaleRuleTests` (SC-01, SC-02, SC-04). **TS-02** Application `Sales/MonthSalesTests`, `Sales/DealPrepaymentTests` (SC-01–SC-06); PostgreSQL `MonthSalesPersistenceTests` (SC-05). **TS-03** `DealsContractTests`, endpoint snapshot, `openapi.json`.
