# Work log and sewing forecast («Журнал робіт», «Прогноз пошиття», stage 5)

«Журнал робіт»: the head of the workshop records that a worker sewed or cut pieces of an item on a day; the item's sewing rate is kept with the record. Work never goes beyond the pieces of the item left to sew or to cut (counted apart): `ProductionOrder.RecordWork` refuses more with 409 «Залишилось пошити 4 шт. із 10…», and `WorkVersion` of the order refuses the second of two people who record at once. More goes only with «Робота понад кількість у позиції» and a reason; it is paid but does not count to the plan, and the item and the list of orders say how many pieces are beyond the task and why ([PRD-D82](../../specs/production/012-task-fabric-work-print/README.md)). A record is never edited: a wrong one is cancelled by «Скасувати» with a reason and frees its pieces. «Зарплата» pays each record at its own rate, and «Робота» and the log show that same amount: cutting by its share, a closed month as it was kept ([PRD-D81](../../specs/production/012-task-fabric-work-print/README.md)); after the item's rate changes, «Робота» counts the records of open months with another rate and «Перерахувати» (`recalculateProductionWork`) moves them to the new one, closed months keep theirs ([PRD-012](../../specs/production/012-task-fabric-work-print/README.md)). Admin and the head of the workshop see the log and the «Робота» section of an item; managers do not. «Прогноз пошиття»: the «Нове» orders still being sewn (a fully sewn order leaves the forecast and takes no time in it) in the saved queue with the approximate end of sewing, from the work left and the capacity of «Параметри ціноутворення». Everyone with orders sees dates; the workshop reorders the queue. The old «Цех» log moves in through an import. SDD: [stage 5](../../specs/production/005-work-log/README.md); [contract](../../contracts/openapi.json), [tables](../../architecture/data-model/production.md).

## Code structure

```text
src/Modules/Production/
  Production.Domain/Production.Domain/
    Orders/ProductionOrder.cs    # RecordWork: the limit of the pieces left
    Work/ProductionWork.cs       # record, kinds, over-plan reasons, cancelling
    Work/WorkDone.cs             # pieces sewn and cut, what is left
    Work/WorkOverPlan.cs         # pieces beyond the task and their reasons
    Work/ProductionWorkErrors.cs # refusals in Ukrainian
    Forecast/ForecastQueue.cs    # saved order of the queue, version
    Forecast/SewingForecast.cs   # work left → working days
  Production.Application/Production.Application/
    Features/Work/
      Queries/                   # GetWorkLog (month, worker, order), GetWorkChoices (workers, items, reasons), GetProductionItemWork
      Commands/                  # CreateProductionWork, VoidProductionWork («Скасувати»), ImportProductionWork (old «Цех»),
                                 # RecalculateProductionWork («Перерахувати» open months to the item's rate)
      Shared/WorkCards.cs        # done counts per item, «Робота» of an item (stale and closed-month rates), row mapping
      Shared/Figures/            # WorkPay (amounts as in «Зарплата»), WorkOverPlanReader (beyond the task, for the list)
      Shared/WorkMessages.cs     # also WorkshopDay (today in Kyiv)
    Features/Forecast/
      Shared/ForecastQueueReader.cs  # «Нове» orders in queue order
      Queries/GetForecast, Commands/SaveForecastQueue
  Production.Infrastructure/.../Persistence/Configurations/ProductionWorkConfiguration.cs
  Production.Api/Production.Api/Endpoints/Work/      # /api/production/work…, items/{itemId}/work
  Production.Api/Production.Api/Endpoints/Forecast/  # /api/production/forecast
```

## Structure diagram

```mermaid
flowchart LR
  Admin[Brevi Admin «Журнал робіт», «Робота», «Прогноз пошиття»] --> Endpoints[Work and Forecast endpoints]
  Endpoints --> UseCases[Work and Forecast use cases]
  UseCases --> Db[(production.Work / ForecastQueues)]
  UseCases --> Orders[(production.Orders / Items / Employees)]
  UseCases --> Params[IPayrollParameterReader] -.Reference.Contracts.-> Reference[«Параметри ціноутворення»]
```

## Tests

- `tests/UnitTests/Production/Work/ProductionWorkRateTests.cs` — one rate for «Робота» and «Зарплата», «Перерахувати», closed months, access.
- `tests/UnitTests/Production/Work/ProductionWorkHandlerTests.cs` — plan limit and over-plan, cancelling, access, import, forecast calculation, forecast access and queue.
- `tests/UnitTests/Production/Work/ProductionWorkLimitTests.cs` — pieces left by kind, over-plan work apart, two people at once.
- `tests/UnitTests/Production/Work/ProductionWorkFiguresTests.cs` — amounts equal to «Зарплата», closed months, work beyond the task and who sees it.
- `tests/UnitTests/Production/Work/ProductionWorkContractTests.cs` — DTOs and operations against the contract.

Focused run: `dotnet test tests/UnitTests/UnitTests.csproj --filter FullyQualifiedName~UnitTests.Production`.

**Data:** [production schema](../../architecture/data-model/production.md)
