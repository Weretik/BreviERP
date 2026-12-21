# Timesheet and payroll («Робочий час», «Зарплата», stage 6)

«Робочий час»: the head of the workshop marks the hours of each worker per day in steps of 15 minutes; every change is kept. «Табель робочого часу» (`getTimesheetMonth`) shows a month as workers by dates; «Днів» counts dates with hours above 0 ([PRD-D80](../../specs/production/006-timesheet-payroll/README.md)). «Зарплата»: for a month, what each worker earned from «Журнал робіт» (sewing, cutting, bonus, master and chief shares, embroidery, adjustments), was paid and is still due; all shares come from «Параметри ціноутворення». Every record is paid at the rate kept with it, the same «Робота» shows; a new item rate reaches open months only by «Перерахувати» ([PRD-D71](../../specs/production/012-task-fabric-work-print/README.md)); Admin closes it, which keeps the calculation (and the month's [report](reports.md)) and locks work, hours and pay in it; an unchosen master or chief does not block closing. The head of the workshop sees it and sets roles and embroidery; payments, adjustments, «Видано» and closing are for Admin. «Імпорт виплат» (`importPayrollPayments`, Admin, preview first) moves the payments of the old «Цех» with dates, months, kinds and voids, author «Перенесення зі старого «Цеху»», so October and November paid there are not due again ([PRD-D79](../../specs/production/012-task-fabric-work-print/README.md)). SDD: [stage 6](../../specs/production/006-timesheet-payroll/README.md); [contract](../../contracts/openapi.json), [tables](../../architecture/data-model/production.md).

## Code structure

```text
src/Modules/Production/
  Production.Domain/Production.Domain/
    Timesheet/WorkshopTimeEntry.cs   # hours of a worker on a day, change history
    Payroll/PayrollMonth.cs          # embroidery, close (kept JSON), reopen
    Payroll/PayrollRole.cs           # master and chief
    Payroll/PayrollMoney.cs          # payment, adjustment, «Видано»
    Payroll/PayrollCalculation.cs    # the pay of a month and its warnings
  Production.Application/Production.Application/
    Features/Timesheet/              # Queries/GetTimesheetDay and GetTimesheetMonth, Commands/SaveTimesheetDay; Shared/ responses, TimesheetDays
    Features/Payroll/
      Queries/                       # GetPayrollMonth, GetPayrollEmployee, GetPayrollYear
      Commands/                      # SetPayrollRoles, SetPayrollEmbroidery; Create/VoidPayrollPayment, Create/VoidPayrollAdjustment,
                                     # SetPayrollIssued («Видано»); ClosePayrollMonth, ReopenPayrollMonth; ImportPayrollPayments (old «Цех»)
      Shared/PayrollSheets.cs        # builds a month or reads the kept one
      Shared/PayrollChanges.cs       # access, open month, change, fresh month
      Shared/PayrollMonths.cs        # «РРРР-ММ», closed-month lock (also used by Work/CreateProductionWork)
      Shared/                        # responses, PayrollInputRules, messages
  Production.Infrastructure/.../Persistence/Configurations/Workshop/PayrollConfiguration.cs
  Production.Api/Production.Api/Endpoints/Timesheet/  # /api/production/timesheet
  Production.Api/Production.Api/Endpoints/Payroll/    # /api/production/payroll…
```

## Structure diagram

```mermaid
flowchart LR
  Admin[Brevi Admin «Робочий час», «Зарплата»] --> Endpoints[Timesheet and Payroll endpoints]
  Endpoints --> UseCases[Timesheet and Payroll use cases]
  UseCases --> Db[(production.TimeEntries / Payroll*)]
  UseCases --> Work[(production.Work / Items / Employees)]
  UseCases --> Params[IPayrollParameterReader] -.Reference.Contracts.-> Reference[«Параметри ціноутворення»]
```

## Tests

- `tests/UnitTests/Production/Payroll/ProductionPayrollHandlerTests.cs` — calculation, warnings, access, payments, closing lock, reopen, timesheet history and versions, the month grid.
- `tests/UnitTests/Production/Payroll/PayrollPaymentImportTests.cs` — old payments: preview, import once, nothing due, all-or-nothing, closed month.
- `tests/UnitTests/Production/Payroll/ProductionPayrollContractTests.cs` — DTOs and operations against the contract.

Focused run: `dotnet test tests/UnitTests/UnitTests.csproj --filter FullyQualifiedName~UnitTests.Production`.

**Data:** [production schema](../../architecture/data-model/production.md)
