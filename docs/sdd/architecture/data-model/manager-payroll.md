# ManagerPayroll schema

Code model reviewed 2026-12-30. `ManagerPayroll.Infrastructure.Persistence.ManagerPayrollDbContext` owns schema `manager_payroll`; migration history is `manager_payroll.__EFMigrationsHistory`. Migration `InitialManagerPayroll` creates the tables ([MPAY-001](../../specs/manager-payroll/001-manager-payroll/README.md)). No foreign keys to other schemas: `UserId` is an Identity user and `DealId` a deal of Deals. An unpaid salary is not stored, it is counted from the deals.

| Table | Identity / relationships / purpose |
| --- | --- |
| Months | PK Id (UUID v7). Period (first day of the month, unique), WorkDays, CreatedAt, UpdatedAt, Version (concurrency token) |
| Salaries | PK Id (UUID v7). MonthId (FK, cascade), UserId, WorkedDays (null = all); unique (MonthId, UserId). A row exists only when days were typed or a payout was made |
| Payouts | PK Id (UUID v7). SalaryId (FK, cascade, unique: one payout per manager and month). ManagerName (≤ 256), WorkDays, WorkedDays, CommissionPercent numeric(5,2), FixedAmount, SalesTotal, RetroBonusTotal, Commission, FixedPart, Amount numeric(18,2) as they were on the payday; PaidOn, PaidAt, PaidBy (≤ 256); RequestId (unique) and RequestHash (64) |
| PayoutDeals | PK Id (UUID v7). PayoutId (FK, cascade), DealId (**unique**: a deal is paid once ever), Title, CustomerName, OpenedOn, PrepaidOn, Total, RetroBonus, Accrual numeric(18,2) |
| Rates | PK Id (UUID v7). FromMonth (first day, unique), CommissionPercent numeric(5,2), FixedAmount numeric(18,2), CreatedAt, UpdatedAt, Version. No row: 4 % and 2 000 грн |
| OutboxMessages | The module's outbox: the expense of a payout and «Журнал дій» events |
