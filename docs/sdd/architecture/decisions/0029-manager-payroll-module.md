# ADR-0029: «Зарплата менеджерів» is a module of its own; the expense of a payout goes through the outbox

- Status: accepted
- Date: 2026-12-30 (client correction 78; owner decisions of 2026-12-28 and 2026-12-30)
- Owner: Виталий (project owner)

## Context

The two service managers earn 4 % of their prepaid deals without the retro bonus and a fixed 2 000 грн for a full month. It was counted by hand in a sheet, and a later change of a deal changed a salary already paid. «Продажі за місяць» on the home page must count the same deals. The deals live in Deals, the people in Identity, the money in Accounting; the workshop has its own payroll by operations in Production.

## Alternatives considered

- Inside Production next to the workshop payroll: rejected by the owner. That payroll counts sewn pieces, closes months and has other people and rights.
- Inside Deals: rejected. Deals would take a dependency on Accounting and keep rates, days and payouts that say nothing about a deal.
- Counting the sales a second time in the new module: rejected. Deals owns the rule of what a sale is (`DealSaleRule`) and answers it to both the chart and the salary.
- Writing the expense in the request, across two schemas: rejected. A failure between the two saves would leave a paid salary without an expense or an expense without a payout.
- Keeping only the paid sum: rejected. The client needs to see what a paid salary was counted from after the deals change.

## Decision

- New module **ManagerPayroll** (`.Api`, `.Application`, `.Contracts`, `.Domain`, `.Infrastructure`), schema `manager_payroll`, aggregates `PayrollMonth` (→ `ManagerSalary` → `SalaryPayout` → `PayoutDeal`) and `PayrollRate` ([MPAY-001](../../specs/manager-payroll/001-manager-payroll/README.md)).
- It reads sales through `Deals.Contracts` `IDealSalesReader`, managers through `Identity.Contracts` `IStaffDirectory`, and writes the expense through `Accounting.Contracts` `IFinanceExpenseBook`, all from `Infrastructure/Adapters`. Nobody references it, so the module graph stays without a cycle ([ADR-0019](0019-module-graph-without-cycles.md)).
- An unpaid salary is counted on every read and stored nowhere. A payout stores a copy of the rates, days and deals; a unique index on the deal id makes a deal paid once, whatever month or manager it moves to.
- The payout and an outbox message are saved together ([ADR-0009](0009-transactional-outbox.md)); the handler makes Accounting match the payout: written once by the payout id, voided when the payout is gone.
- `DealId` moved to the shared kernel ([ADR-0020](0020-shared-kernel-ids-across-modules.md)), because this module stores it.
- The page `manager-payroll` belongs to no role by default: only the director sees it.

## Consequences

- One more schema, migration history (`manager_payroll.__EFMigrationsHistory`) and outbox.
- The expense can appear later than the payout; the page shows its state.
- A deal corrected after the payout changes nothing. If the client asks for corrections, they are a new part of `PayrollMonth`.
- Another rule per manager would be rates with a user id on `PayrollRate`.

## Sources and checks

- `src/Modules/ManagerPayroll/`, `src/Modules/Deals/Deals.Contracts/.../Sales/`, `src/Modules/Accounting/Accounting.Contracts/.../Expenses/`, `AccessCatalog` (`manager-payroll`).
- Tests: `tests/UnitTests/ManagerPayroll/`, `tests/IntegrationTests/ManagerPayroll/`, `tests/ArchitectureTests/Modules/Office/ManagerPayrollDependencyTests.cs`.
