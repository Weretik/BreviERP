# Fabric stock «Склад тканин» (Warehouse module)

Metres of each fabric of «Тканини» (by FAB- code) in each colour. A pair is a fabric (canonical code; FAB-067 is FAB-023 and FAB-077 is FAB-078) in a normalised colour; its lines keep their own codes. Balances change only through movements: opening (once per pair, zero allowed), receipt of the offer picked, issue without an order (may go below zero), issue to an order item, «Уточнити» to a counted total with a reason, and reversal. Openings, receipts, corrections and issues without an order can be edited (date, metres, supplier/document or purpose, the offer and colour of a receipt, the pair of an issue), voided («Скасувати», kept with no effect) and restored to the state before the last change; each change is a revision with values before and after. Each movement keeps before / change / after, the operation date apart from the record time, and the person; a line's chain runs by operation date. Every form sends an operation id, so a repeat never moves the fabric twice. Open orders of «Швейний цех» reserve the plan of an item until any «Фактична витрата» of it is saved (any fabric, any metres: the whole item is freed, WH-D71) or the item is «Завершено» (WH-D72). Fabric goes to an item by actual cutting («Видача на завдання» in «Рух тканини» or the «Тканина» tab): the products cut and the real pairs, never more than a pair holds («Не вистачає 2 м: на складі 12 м.» refuses the whole issue); each planned part is compared with P × n / N, lines are «планова», «заміна» or «додаткова»; the item plan is saved at the first issue and changes by «Оновити план»; order-issue movements can be edited and voided too; «Фактична витрата» records what a task item really used, row by row (any held pair, metres, its own day, the plan unchanged; one count of products for the record compares each colour with the plan of these products only, WH-D78), and corrects or voids a row through its movement ([WH-011](../../specs/warehouse/011-actual-usage/README.md)); «Повернення на склад» (`returnItemFabric`, kind `Return`) brings unused metres of a pair back from an item, never more than it got, on an open or closed order; the tab shows per part its own fabric issued, returned, used, other fabrics of a planned layer as rows «Заміна» (WH-D74), lining and insulation without a plan apart (WH-D76), the plan of the products cut and overuse above the whole plan of the item (PRD-D77), and every pair the item got; returns count under «На завдання» in «Рух тканини» and come off the task's issues in «Витрата за період» and «Звіти цеху»; the saved plan follows a new quantity (by its norm per product) and is replaced by today's plan after new colours ([PRD-012](../../specs/production/012-task-fabric-work-print/README.md)); «Рух тканини» shows «На 1 виріб»; it searches every text of a movement, filters by operation-date period and by kind chips with counts (receipts, to items, one-off, adjustments, openings, cancelled) and shows «Залишок пари» after each movement; «Залишки» shows per pair what open plans book («У броні»), «Вільно» (may go below zero), what to order, the tasks behind the booking and the latest movement. Four read-only reports, each its own page of «Права доступу»: «План і факт» (main fabric of fully issued items by model, weighted per product, by the period of the last issue), «Бронь і що замовити» (stock handed to open plans by order date, what to order, the fabric supplier and «Потрібно до»), «Вартість складу» (positive balances at the lowest group price, owner only) and «Фурнітура до замовлення» (accessory need of open orders by model composition, with the nearest due date). Everyone with access reads «Залишки», «Рух тканини» and «Початкові залишки»; the head of the workshop and Admin write. «Перенесення з v133» replaces the whole stock with the old «Цех» from its D1 export (dry run first; records entered in Brevi are removed only on confirmation; the same export again changes nothing). Own module and schema since [WH-001](../../specs/warehouse/001-warehouse-module/README.md) (first in [PRD-004](../../specs/production/004-fabric-stock/README.md)); ledger rules [WH-002](../../specs/warehouse/002-ledger-rules/README.md); edits [WH-003](../../specs/warehouse/003-movement-revisions/README.md); issue by cutting [WH-004](../../specs/warehouse/004-issue-by-cutting/README.md); reports [WH-005](../../specs/warehouse/005-reports/README.md); transfer from v133 [WH-006](../../specs/warehouse/006-v133-transfer/README.md); journal search [WH-007](../../specs/warehouse/007-movement-journal/README.md); stock booking columns [WH-008](../../specs/warehouse/008-stock-booking-columns/README.md); to-order dates [WH-009](../../specs/warehouse/009-to-order-dates/README.md); report periods and issues to tasks / one-off in «Витрата за період» [WH-010](../../specs/warehouse/010-report-periods/README.md); [contract](../../contracts/openapi.json), [tables](../../architecture/data-model/warehouse.md).

Supplier card ([CARD-001](../../specs/crm/008-counterparty-cards/README.md)): `GET /api/warehouse/fabric-stock/movements?supplierId=` returns receipts of that supplier, matched by the stored supplier id or, for older receipts, by the supplier name typed in the form.

## Code structure

```text
src/Modules/Warehouse/
  Warehouse.Domain/Warehouse.Domain/Stock/
    FabricStock.cs               # line + its movements: Move, Reverse, Transfer, Restate (chain by date); version
    FabricMovement.cs            # kinds, details, before/change/after, destination, operation id, reversal mark
    FabricAliases.cs             # reviewed alias groups FAB-023/067, FAB-078/077 and their identity
    StockPair.cs                 # pair of a group and colour: Open, Receive, Issue, Adjust; spending order; version
    FabricMovementRevision.cs    # edit / void / restore with the state before and after
    StockOperation.cs            # form submission by operation id (repeat → saved result)
    StockTransfer.cs             # journal of v133 transfers (export hash, counts, who, when)
    FabricIssue.cs               # «Видача» package by cutting + lines over movements (Planned/Replacement/Additional), reversal
    FabricItemPlan.cs            # saved plan of an item (parts, layers), comparison plan P × n / N; Match: the part a used fabric closes
    FabricUse.cs                 # a used fabric and colour for Match
    Plans/Facts/FabricCoverage.cs  # what issue lines closed of a plan, old lines without a part included (WH-D73); the metres left to write off (WH-D77); whether usage was recorded (WH-D71)
    Plans/Facts/FabricRoles.cs     # the role of a used fabric: the plan, its name, what the line says (WH-D76)
    Plans/Facts/FabricItemFacts.cs # the fact by the fabric really used: parts, replacements, overuse (WH-D74)
    StockColor.cs                # colour text and NFC key
  Warehouse.Application/Warehouse.Application/
    Abstractions/                # IWarehouseDbContext; ports IWarehouseProductionReader, IWarehouseReferenceReader, IWarehouseStaffReader
    Features/Stock/
      Commands/                  # OpenFabricStock, ReceiveFabric, IssueFabric, AdjustFabricStock (the pair commands);
                                 # EditFabricMovement, VoidFabricMovement, RestoreFabricMovement; ReverseFabricMovement («Сторно»);
                                 # CreateFabricIssue (issue by cutting), RefreshItemFabricPlan («Оновити план»), ReverseFabricIssue,
                                 # ReturnItemFabric («Повернення на склад»);
                                 # TransferStock (V133Source reads and checks the export, V133Writer writes and replays it)
      Queries/                   # GetFabricStock («Залишки»), GetFabricStockChoices, GetFabricMovements («Рух тканини»),
                                 # GetFabricMovementHistory («Історія правок»), GetFabricIssueItems, GetProductionItemFabric, GetFabricAvailability (what a new task can count on: balance, held by open tasks, free; «Нове завдання»),
                                 # GetFabricConsumption (period summary), GetFabricPlanFact, GetFabricBooking, GetFabricValuation, GetHardwareOrder
      Shared/
        WarehouseActor.cs        # CanMoveStock, SeesStockValue, CanImport, CanIssueFabric(item)
        WarehouseColors.cs       # a new line takes a colour of «Кольори» (REF-006)
        StockReservations.cs     # plans of «Нове» items (from Production) minus what issues covered
        StockChanges.cs          # actor, offer check, line lookup or creation, save with 409
        StockPairs.cs            # load a pair, restate touched ledgers, save with the operation
        StockOperations.cs       # request hash and replay
        StockRules.cs, StockList.cs, StockMessages.cs, MovementRevisions.cs, ItemPlans.cs (saved plan follows the item), ItemFabricCards.cs, FabricBookingCalculator.cs
        Issues/ItemFabricFlow.cs # issued, returned and used of an item by pair
        Facts/StockFacts.cs      # issues of a period and balances at a date for «Звіти цеху»
  Warehouse.Infrastructure/Warehouse.Infrastructure/Persistence/  WarehouseDbContext (schema warehouse), FabricStockConfiguration, migrations
  Warehouse.Api/Warehouse.Api/Endpoints/   # one <UseCase>/ folder per operation, mapped by its group
    FabricStock/      # /api/warehouse/fabric-stock (policy access:fabric-stock)
    OrderItemFabric/  # /api/warehouse/orders/{id}/items/{itemId}/fabric… and /api/warehouse/orders/fabric-availability (policy access:production-orders)
    Reports/          # /api/warehouse/reports/… (a policy per report: access:fabric-plan-fact, access:fabric-booking, access:fabric-valuation, access:hardware-order)
src/Modules/Production/Production.Domain/Production.Domain/FabricPlans/  # FabricPlanParts, PlanColor
src/Modules/Production/Production.Application/Production.Application/Features/FabricPlans/Shared/  # ProductionFabricPlans and ProductionAssemblies for the stock
src/Modules/Production/Production.Contracts/Production.Contracts/FabricPlans/IStockFacts.cs  # issues and balances: port Production declares, Warehouse implements (ADR-0019)
src/Modules/Warehouse/Warehouse.Application/Warehouse.Application/Features/Stock/Shared/Facts/StockFacts.cs  # its implementation
src/Modules/Warehouse/Warehouse.Infrastructure/Warehouse.Infrastructure/Adapters/
  Reference/WarehouseReferenceReader.cs    # Reference.Contracts fabrics with price, suppliers, colours
  Identity/WarehouseStaffReader.cs         # Identity.Contracts IStaffDirectory
src/Modules/Production/Production.Infrastructure/Production.Infrastructure/Contracts/FabricPlans/ProductionStockReader.cs  # IStockFacts for «Звіти цеху»
src/Modules/Warehouse/Warehouse.Infrastructure/Warehouse.Infrastructure/Adapters/Production/WarehouseProductionReader.cs  # Production.Contracts IOrderFabricPlans (ProductionFabricPlans, ProductionAssemblies)
```

## Structure diagram

```mermaid
flowchart LR
  Admin[Brevi Admin «Склад тканин» and tab «Тканина»] --> Endpoints[Warehouse endpoints]
  Endpoints --> UseCases[Stock use cases]
  UseCases --> Db[(warehouse.FabricStocks / FabricMovements / FabricIssues / FabricIssueLines / FabricItemPlans)]
  UseCases --> Plan[IWarehouseProductionReader] -.Production.Contracts.-> Production[Production plans, orders, history]
  UseCases --> Reference[IWarehouseReferenceReader] -.Reference.Contracts.-> Ref[Reference fabrics, suppliers, colours]
  Reports[Production «Звіти цеху»] --> Port[IProductionStockReader] --> Facts[IStockFacts port] -.implemented by.-> StockFacts[Warehouse StockFacts]
```

## Tests

- `tests/UnitTests/Warehouse/Stock/WarehouseLedgerTests.cs` — WH-002: opening once per pair, receipt by offer, issue order and shortage, «Уточнити» limits, operation id repeat, chain by date, paging and filters, alias identity, colour key.
- `tests/UnitTests/Warehouse/Stock/WarehouseMovementJournalTests.cs` — WH-007: pair balance across alias codes, kind counts under search and period, period order.
- `tests/UnitTests/Warehouse/Stock/WarehouseRevisionTests.cs` — WH-003: edit and restatement, date and pair change, void, restore one change at a time, revision guard, signs, access.
- `tests/UnitTests/Warehouse/Stock/Usage/WarehouseUsageBookingTests.cs` — WH-D71–D74: usage lifts the booking of the whole item, replacements apart, «Завершено», old lines, layers, returns.
- `tests/UnitTests/Warehouse/Stock/Usage/WarehouseUsageLayerTests.cs` — WH-D76, WH-D77: lining and insulation apart, the rest of a part.
- `tests/UnitTests/Warehouse/Stock/Usage/WarehouseUsageProductsTests.cs` — WH-D78: the products of a usage and its comparison.
- `tests/UnitTests/Warehouse/WarehouseIssueByCuttingTests.cs` — WH-004: plan of a cut once per part, coverage over lines, saved plan and refresh, operation repeat, products limit, edit and void of order-issue movements, split lines keep their pair.
- `tests/UnitTests/Warehouse/WarehouseItemReturnTests.cs` — PRD-012: return once and within what was issued, used and overuse per part, «Звіти цеху» net, plan follows quantity and colours.
- `tests/UnitTests/Warehouse/WarehouseReportTests.cs` — WH-005: plan and fact (full issue, comparability, weighted totals), booking allocation and queue, valuation by group price with shortages, accessory need by code class, «На 1 виріб».
- `tests/UnitTests/Warehouse/Stock/WarehouseStockHandlerTests.cs` — receipt and reversal, access and prices, plan by colour, issue purposes, reversal of an issue, colours of a new line, stock facts.
- `tests/UnitTests/Warehouse/Stock/WarehouseTransferTests.cs` — WH-006: dry run, apply and repeat, refused export (broken, truncated, order missing in Brevi), confirmation of own records, Admin only.
- `tests/UnitTests/Warehouse/FabricStockContractTests.cs` — DTOs and operations against the contract.
- `tests/ArchitectureTests/Modules/Workshop/WarehouseDependencyTests.cs` — layers and schema.

Focused run: `dotnet test tests/UnitTests/UnitTests.csproj --filter FullyQualifiedName~UnitTests.Warehouse`.

**Data:** [warehouse schema](../../architecture/data-model/warehouse.md)
