# ManagerPayroll «Зарплата менеджерів»

«Менеджер сервісу → Зарплата менеджерів»: the salary of the service managers for a chosen month. Each manager's sales (deals with a prepayment, by opening date, [DEAL-004](../../specs/deals/004-deal-prepayment-month-sales/README.md)), the base without the retro bonus, the percent of it, the fixed part by days worked, the sum and the deals it is counted from; the deals left out with the reason. «Виплатити» freezes the salary with its deals and writes one expense to «Бухгалтерія»; «Скасувати виплату» removes it and voids the expense. Working days, days worked and rates (from a month on) are editable. [SDD](../../specs/manager-payroll/001-manager-payroll/README.md), [ADR-0029](../../architecture/decisions/0029-manager-payroll-module.md), [contract](../../contracts/openapi.json), [tables](../../architecture/data-model/manager-payroll.md). Access: page `manager-payroll` (view = the report, create = «Виплатити», edit = days and rates, delete = «Скасувати виплату»); no role has it by default, the Director always passes. The workshop payroll of Production is another feature and is not touched.

| Use case | HTTP (under `/api/manager-payroll`) | operationId | Access |
| --- | --- | --- | --- |
| `GetPayrollMonth` | GET `{month}` | `getManagerPayrollMonth` | View |
| `SetPayrollDays` | PUT `{month}/days` | `setManagerPayrollDays` | Edit |
| `GetPayrollRates`, `SetPayrollRates` | GET, PUT `rates` | `getManagerPayrollRates`, `setManagerPayrollRates` | View; Edit |
| `GetPayoutOptions` | GET `payout-options` | `getManagerPayoutOptions` | Create |
| `CreatePayout` | POST `{month}/payouts` (`requestId`, `expectedAmount`) | `createManagerPayout` | Create |
| `CancelPayout` | DELETE `payouts/{id}` | `cancelManagerPayout` | Delete |

## Code structure

```text
src/Modules/ManagerPayroll/
  ManagerPayroll.Domain/ManagerPayroll.Domain/
    Calculation/     # PayrollPeriod, SalaryRates, SalaryDays (value objects), SalaryCalculation (deals → lines → sums), errors
    Months/          # PayrollMonth (root: SetDays, Pay, CancelPayout) → ManagerSalary, ids, errors
      Payouts/       # SalaryPayout (frozen copy) → PayoutDeal; PayoutOrder
      Events/        # SalaryPayoutRecorded, SalaryDaysChanged for «Журнал дій»
    Rates/           # PayrollRate (root, one per starting month)
  ManagerPayroll.Application/ManagerPayroll.Application/
    Abstractions/    # IManagerPayrollDbContext, IPayrollMonthRepository; Sources/: ports of deals, managers, expenses
    Features/Months/{Queries/GetPayrollMonth,Commands/SetPayrollDays,Shared}/   # Shared: MonthDeals (which deals a salary takes), RatesInForce
    Features/Payouts/{Commands/{CreatePayout,CancelPayout},Queries/GetPayoutOptions,Shared}/   # Shared: SyncPayoutExpenseOutboxHandler
    Features/Rates/{Commands/SetPayrollRates,Queries/GetPayrollRates}/
    Features/Activity/EventHandlers/                # SalaryPayoutActivity, PayrollSettingsActivity
  ManagerPayroll.Infrastructure/ManagerPayroll.Infrastructure/
    Persistence/     # ManagerPayrollDbContext (schema manager_payroll, outbox), configurations, repository, migrations
    Adapters/        # PayrollDealReader (Deals), PayrollStaffReader (Identity), PayrollExpenseBook (Accounting)
  ManagerPayroll.Api/ManagerPayroll.Api/
    Endpoints/Months/    # GetManagerPayrollMonth, SetManagerPayrollDays
    Endpoints/Payouts/   # CreateManagerPayout, CancelManagerPayout, GetManagerPayoutOptions
    Endpoints/Rates/     # GetManagerPayrollRates, SetManagerPayrollRates
    Access/ManagerPayrollAccess.cs   # access:manager-payroll
```

## Tests

`dotnet test tests/UnitTests/UnitTests.csproj --filter FullyQualifiedName~UnitTests.ManagerPayroll` (formula with the client's examples, month and payout rules, report, payout, repeat, cancel, expense handler, «Журнал дій», contract and access); `FinanceExpenseBookTests` (the Accounting side); `tests/IntegrationTests` `PayrollPersistenceTests` (two payouts at once, a deal paid once, on PostgreSQL); `tests/ArchitectureTests` `ManagerPayrollDependencyTests`; `tests/HostApiTests` endpoint snapshot.
