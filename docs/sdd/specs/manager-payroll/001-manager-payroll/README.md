# MPAY-001 — «Зарплата менеджерів»

**Status:** implemented 2026-12-30 (branch `feat/manager-payroll-monthly-sales`). **Module:** ManagerPayroll (new, schema `manager_payroll`, [ADR-0029](../../../architecture/decisions/0029-manager-payroll-module.md)). **Source:** client correction 78 (the client's answers of 2026-12-29), owner decisions of 2026-12-28 (own module, page in the CRM section, director only, the workshop payroll untouched) and 2026-12-30 (the payout is marked in the report and writes the expense to «Бухгалтерія»). **Depends on:** [DEAL-004](../../deals/004-deal-prepayment-month-sales/README.md). **Frontend:** brevi-web page «Менеджер сервісу › Зарплата менеджерів», same branch name.

## Why

The two service managers earn a percent of their prepaid deals and a fixed part. The month was counted by hand in a sheet; a later change of a deal silently changed a salary already paid.

## Rules

- **R-01 Counted deals.** Sales of the month by DEAL-004 R-03 and R-04 whose responsible is the manager. A deal paid in any earlier payout is never paid again.
- **R-02 Commission.** Base of a deal = total − retro bonus. Accrual of a deal = base × percent, rounded to kopecks (half away from zero); the commission is the sum of the lines, so the list always adds up.
- **R-03 Fixed part.** Fixed amount ÷ working days of the month × days worked, rounded to kopecks. Working days default to Monday–Friday of the month; days worked default to all of them. The director can change both (whole days, worked ≤ working).
- **R-04 Rates.** Percent (0–100) and fixed amount, the same for every manager, from a month on. Default: 4 % and 2 000 грн. A month uses the latest rates that start in it or earlier.
- **R-05 Managers.** Active employees with the role Manager, blocked ones who have counted deals in the month, and everyone already paid for it.
- **R-06 Payout.** One payout per manager and month, for the whole accrued sum. It carries `expectedAmount`, the sum the page showed: when the calculation differs, 409 and nothing is saved. A zero sum cannot be paid. The payday is not after today and not before 01.10.2026 (the current books).
- **R-07 Frozen after payout.** The payout keeps a copy of the rates, days and every deal line. Later changes of deals, rates or days change nothing in it; the days of a paid manager cannot be changed. No extra pay or deduction appears in later months.
- **R-08 Left out.** The month lists the deals that do not count, with the reason: no prepayment, failed, currency, no manager (nobody or an employee without the role Manager), already paid in another month or to another manager, or added after the manager's payout.
- **R-09 Expense.** The payout writes one expense to «Бухгалтерія» (account and category chosen in the dialog, one-time counterparty = the manager's name) through the outbox, with the payout id as its request id, so a retry never makes a second one. The page shows «записується», «записано» or «анульовано» per payout.
- **R-10 Cancel.** «Скасувати виплату» removes the payout, unfreezes the manager's month and voids the expense.
- **R-11 Access.** Page `manager-payroll` «Зарплата менеджерів» (group «Менеджер сервісу»): View the report, Create payouts, Edit days and rates, Delete a payout. No role has it by default: only the director. The group and «Права доступу» can grant it.
- **R-12 Journal.** Payouts, cancelled payouts, changed days and rates are written to «Журнал дій».

## Scenarios

- **SC-01** 100 000 − 10 000 retro: base 90 000, commission 3 600, full month 5 600.
- **SC-02** No prepayment: the deal is under «Не враховано», not in the sum.
- **SC-03** 20 working days, 10 worked: fixed part 1 000.
- **SC-04** Paid, then the deal's sum changes: the paid sum and lines stay.
- **SC-05** Paid November; a deal moves to December: not in December's salary, listed as already paid.
- **SC-06** Double click on «Виплатити»: one payout, one expense.
- **SC-07** The deals changed while the dialog was open: 409 «Розрахунок змінився…».
- **SC-08** The expense could not be written at once: the payout stays, the outbox retries.
- **SC-09** Payout cancelled: the expense is voided, the month is counted live again.
- **SC-10** Rates changed from January: December keeps the old ones.
- **SC-11** A Manager or Admin gets 403.

## HTTP (under `/api/manager-payroll`, page `access:manager-payroll`)

| Method, route | operationId | Action | Body / answer |
| --- | --- | --- | --- |
| GET `{month}` (`yyyy-MM`) | `getManagerPayrollMonth` | View | `ManagerPayrollMonthDto`; 400 |
| PUT `{month}/days` | `setManagerPayrollDays` | Edit | `{ workDays, managers: [{ userId, workedDays }] }` → 204; 400, 409 |
| GET `rates` | `getManagerPayrollRates` | View | `ManagerPayrollRatesDto[]`, newest first |
| PUT `rates` | `setManagerPayrollRates` | Edit | `{ fromMonth, commissionPercent, fixedAmount }` → 204; 400, 409 |
| GET `payout-options` | `getManagerPayoutOptions` | Create | accounts and expense categories |
| POST `{month}/payouts` | `createManagerPayout` | Create | `{ requestId, userId, accountId, categoryId, paidOn, expectedAmount }` → 204; 400, 404, 409 |
| DELETE `payouts/{id}` | `cancelManagerPayout` | Delete | 204 (repeat 204); 409 |

**Rate limit decision:** cheap signed-in calls of one page used by one person; the global soft limit is enough. **Idempotency decision:** the payout takes a `requestId` saved with it under a unique index with a hash of the data: a repeat answers 204, other data under the same id 409. The expense is idempotent by the payout id. Days and rates are replaced as a whole; the cancel is repeatable.

## Data (schema `manager_payroll`)

- `Months`: `Id uuid` PK; `Period date` unique (first day); `WorkDays`; `CreatedAt`, `UpdatedAt`; `Version` (concurrency token).
- `Salaries`: `Id uuid` PK; `MonthId` FK cascade; `UserId int`; `WorkedDays int null`; unique (month, user).
- `Payouts`: `Id uuid` PK; `SalaryId` FK cascade, unique; manager name, days, rates, totals, `Amount numeric(18,2)`; `PaidOn date`, `PaidAt`, `PaidBy`; `RequestId uuid` unique, `RequestHash`.
- `PayoutDeals`: `Id uuid` PK; `PayoutId` FK cascade; `DealId uuid` **unique** (a deal is paid once, ever); title, client, opening day, prepayment day, total, retro bonus, accrual.
- `Rates`: `Id uuid` PK; `FromMonth date` unique; `CommissionPercent numeric(5,2)`, `FixedAmount numeric(18,2)`; `Version`.
- `OutboxMessages`: expense and «Журнал дій».
- Rollout: migration `InitialManagerPayroll` creates the schema before the deploy; nothing else changes. Rollback: revert the code; the schema is ignored.

## Race guards

Two payouts at once: the month's `Version`, the unique salary of a user, the unique `RequestId` and the unique `DealId`; the loser gets 409. The expense handler reads the payout again after it recorded the expense: a payout cancelled in between is voided at once.

## Design

| Layer | Path (under `src/Modules/ManagerPayroll/`) | Responsibility |
| --- | --- | --- |
| Domain | `Months/` (`PayrollMonth` root → `ManagerSalary` → `SalaryPayout` → `PayoutDeal`), `Months/Events/`, `Calculation/` (`PayrollPeriod`, `SalaryRates`, `SalaryDays`, `SalaryCalculation`), `Rates/` (`PayrollRate` root) | R-01–R-07 |
| Application | `Features/Months/`, `Features/Payouts/`, `Features/Rates/`, `Features/Activity/` | R-05–R-12 |
| Infrastructure | `Persistence/`, `Adapters/` | ports |
| Accounting | `Accounting.Contracts/Expenses/IFinanceExpenseBook` | R-09, R-10 |
| Identity | `AccessCatalog` `manager-payroll`; `IStaffDirectory.ListByIdsAsync` | R-05, R-11 |

## Tasks and evidence

- **TS-01** Domain: calculation (SC-01, SC-03), month and payout rules (SC-04, SC-07, SC-09), rates (SC-10). **TS-02** Application on SQLite: report, payout, repeat, cancel, expense handler (SC-02, SC-04–SC-09). **TS-03** API: contract and access (SC-11). **TS-04** Architecture: `ManagerPayrollDependencyTests`, module lists, folder size. **TS-05** Accounting: `FinanceExpenseBookTests`. **TS-06** PostgreSQL: `PayrollPersistenceTests` (races, a deal paid once).

## Open

- **Not reconciled with the November sheet**: the sheet «Brevi — задолженность клиентов» is not available to the developers.
- Temporary choices the client confirms in one letter: a failed prepaid deal does not count; no correction after a payout; working days are Monday–Friday without holidays unless the director changes them.

## Audit 2026-12-30 (backend, DEAL-004 and MPAY-001)

Checked against the module, database, idempotency and rate limit rules and the DDD checklist.

- Aggregate roots `PayrollMonth` and `PayrollRate` carry `IAggregateRoot`; days and payouts change only through the root, every rule is checked there; ids are typed, values are `readonly record struct`, factories return a result.
- Queries are projections without tracking and do not load the aggregate; one save per command; every unique key and the month's version have a test on PostgreSQL.
- Other modules are reached only through `Contracts` and the outbox; the module graph has no cycle; nobody references ManagerPayroll.
- Folders hold at most six files, no shared helper folders; the longest new file is `PayrollMonth.cs`, 112 lines.
- Maps, C4, ADR, access catalogue, endpoint snapshot and `openapi.json` match the code (CI checks).
- Found and fixed: the test folders `Accounting/Ledger` and `Deals/Application/Editing` grew to seven files, two tests moved to `Reports` and `Sales`.
- Not verified: the November sheet (see «Open»); the deployed environment.
