# PRD-012 Fabric, work, print and history of a production task (client corrections 13.12)

Status: implemented 2026-12-14. Changes [PRD-006](../006-timesheet-payroll/README.md) (PRD-D42), [WH-004](../../warehouse/004-issue-by-cutting/README.md) and [CAT-020](../../catalog/020-model-passports/README.md) R-13. Admin: brevi-web spec `docs/specs/admin/production/012-task-fabric-work-print`.

## Goal

The client (Юлія, messages 69–80 of 13.12.2026) described how a task of the workshop must work: the head of the workshop records per item the fabric really used and who cut and sewed how much, each with its real date; the records reach «Склад тканин» and «Зарплата» by themselves; the task prints with the model passports; its history shows what changed; old tasks come over with their work; shipments go in parts. Most of it was already built (tabs «Робота» and «Тканина», issue by cutting, «Історія змін», shipments in parts, work import, closed months). This change closes the gaps found against the code.

## Scope

| Item of the client | Already in place | This change |
| --- | --- | --- |
| 1 Tabs «Тканини» and «Робота» | Issue by cutting with real metres (WH-004), work log with the item's rate (PRD-005), both in the general journals | Fabric used and returned per pair (R-04) |
| 2 Real dates | Work date and operation date are their own fields; pay and reports go by them | — |
| 3 Print with passport | One A4 sheet per item | Passports reach the print (R-01) |
| 4 History, copy, cancel | «Історія змін» with before/after, copy without work or shipments, cancel frees only the open plan | The planned fabric line and a plan that follows quantity and colours (R-05, R-06) |
| 5 Transfer of old tasks | Orders, stages, files, the work log and the old payments move in | A moved item finds its model passport by code (R-01); old payments move with their history (R-09) |
| 6 Fabric by material and colour | Plan, booking, issued per part and layer | Returned, used and overuse per part (R-04) |
| 7 Shipments in parts | Date and pieces of each, shipped of each item | «Кількість не підтверджена» (R-07) |
| 8 One rate for work and pay | Closed month keeps its pay | Pay uses the record's rate; explicit «Перерахувати» (R-02, R-03) |

## Decisions

| ID | Decision |
| --- | --- |
| PRD-D71 | «Зарплата» pays every record at the rate kept with it, the same «Робота» shows. A new rate of an item reaches its records only by «Перерахувати» (`recalculateProductionWork`): records not cancelled in open payroll months take the item's current rate, with one «Історія змін» line «Роботу перераховано» (records and old rates → new rate). A repeat finds nothing to change. Admin and the head of the workshop, on any order that is not deleted. This replaces the «current rate while the month is open» rule of PRD-D42. |
| PRD-D72 | A closed month keeps its records' rates and its calculation; «Робота» counts the records of other months with another rate (`staleRateRows`) and those of closed months apart (`closedRateRows`). |
| PRD-D73 | «Друк завдання + паспорт моделі»: `getProductionOrderPassports` lists each item with `hasPassport`, file name and pages; `getProductionItemPassport` streams the PDF through the API (the CDN has no CORS). Both need only the «Виробничі завдання» page. An item finds its model by its Catalog product, or, moved from the old «Цех» without one, by its model code. No passport: the print names the model and still prints the sheet. |
| PRD-D74 | «Повернення на склад» (movement kind `Return`, `returnItemFabric`): metres of a pair issued to an item and not used come back to the pair's first line, at most issued minus returned, on an open or closed order, with an operation id. Used = issued − returned. Per planned part the tab shows returned, used, the plan of the products cut (P × n / N, the whole plan once all are cut) and overuse beyond the whole plan (PRD-D77), each part apart, so lining or insulation never mixes with the main fabric. «Рух тканини» lists returns under «На завдання»; «Витрата за період» and «Звіти цеху» take a return off the task's issue. A return may be edited, voided and restored like an issue. |
| PRD-D75 | The saved plan of an item follows the item: a new quantity scales it by its own norm per product (the version stays); other colours or fabric replace it with today's plan at the next issue, like «Оновити план». Issues, work and shipments already made stay. A change of the planned metres is a history line «Плановий розхід тканини, м». |
| PRD-D76 | `shipmentUnconfirmed` of an item (card and list): it stands at «Фактично відвантажено» or later with no shipment, as old orders came over. The Admin shows «Кількість не вказана» instead of 0 (on the item, in the header and in the list, with any known pieces apart); a real shipment then gives the number. A «Закрите» order is shipped in full (24.12.2026): `shippedQuantity` of its items is their quantity, never unconfirmed, and no shipment or write-off is made. |

| PRD-D77 | Client answer Q-04: overuse is the used metres above the whole plan of the item (every product of the order, not only those cut), per planned part: main fabric, lining and insulation each against their own plan. «План розкроєних» stays as information. |
| PRD-D78 | Client answer Q-03: an unconfirmed shipment (PRD-D76) gets its real pieces in place by «Вказати кількість» (`confirmProductionShipment`): one shipment with the pieces, date and comment, the stage stays, nothing is written off again, and «Історія змін» writes «Кількість відвантаження» (не підтверджена → N шт.). Once given it cannot be given again (409); later parts go by «Відвантажити». Admin and the head of the workshop. |
| PRD-D79 | Client answer Q-02: October and November 2026 were paid in the old «Цех». «Імпорт виплат» (`importPayrollPayments`, Admin) moves each old payment as a payment of «Зарплата»: employee by name, month (given or of the paid date), date, kind, amount, comment, author «Перенесення зі старого «Цеху»», and a void with its reason. The month's «Виплачено» counts it, so nothing paid is due again, and the payment list keeps the history. A preview (`dryRun`) shows every row; one bad row (unknown employee, future or closed month) saves nothing. The request id comes from the old id, so a repeat moves nothing twice. December is reconciled after the transfer. Replaces PRD-D47 for payments. |
| PRD-D81 | Client correction 44 (24.12.2026): «Робота» of an item and «Журнал робіт» carry `amount` of each record, counted by the same `PayrollCalculation.WorkAmount` as «Зарплата»: sewing = pieces × rate, cutting = pieces × rate × CUTTING_RATE, rounded once at the end (9 × 434,61 × 21,74 % = 850,36). A record of a closed month shows the amount kept when the month was closed. A cancelled record counts in no total. |
| PRD-D82 | Client correction 42 (24.12.2026): pieces beyond the task are the work marked «понад кількість» plus, for old records or a quantity lowered later, what the plan holds above the quantity; sewing and cutting apart, cancelled records left out, with the reasons (an old excess has none). `getProductionItemWork` and the items of `getProductionOrders` give `overPlanSewn`, `overPlanCut`, `overPlanReasons`; in the list only for those who see «Робота» (PRD-D37), zero for a manager. |

## Questions to the client (asked and answered 14.12.2026)

| ID | Question | Answer |
| --- | --- | --- |
| Q-01 | Is there a separate «видано в цех» step before cutting, apart from the metres used per task? | No separate step: the head of the workshop writes the metres used on the task, only they leave the stock; leftovers come back by «Повернення на склад», at most what was issued, so metres never written off are not added twice. No change. |
| Q-02 | Did the old «Цех» keep payments; which month is the last one paid; which month to reconcile? | October and November are paid; the old records of who got what move in with their history, and nothing paid is due again: PRD-D79. |
| Q-03 | Should old «Фактично відвантажено» items get their real pieces later? | The head of the workshop gives the real pieces in the old record, not a new shipment: PRD-D78. |
| Q-04 | Overuse against the whole item plan or the products cut? | The whole plan of the order, per model and material: PRD-D77. |

## Requirements and acceptance

| ID | Requirement | Acceptance | Test |
| --- | --- | --- | --- |
| R-01 | Passports for the print | PRD-012-A1: an item lists its passport, the PDF streams; a model without one is named and 404; a moved item finds the model by code | `ProductionPassportTests` |
| R-02 | One rate in «Робота» and «Зарплата» | PRD-012-A2: after a rate change the pay keeps the record's rate until «Перерахувати»; a repeat changes nothing | `ProductionWorkRateTests.Payroll_pays_the_rate_of_the_record_until_it_is_recalculated` |
| R-03 | Closed months stay | PRD-012-A3: «Перерахувати» leaves a closed month's record | `ProductionWorkRateTests.A_closed_month_keeps_its_rate` |
| R-04 | Returned, used, overuse | PRD-012-A4: a return adds back once, never more than issued, and the part shows used and overuse; «Звіти цеху» net it | `WarehouseItemReturnTests.Unused_fabric_returns_to_the_stock_and_the_item_shows_what_it_used` |
| R-05 | Plan follows the item | PRD-012-A5: a new quantity scales the saved plan and the booking; new colours replace it; issues stay | `WarehouseItemReturnTests.The_saved_plan_follows_a_new_quantity_and_new_colours` |
| R-06 | History of the planned fabric | PRD-012-A6: a quantity change writes «Плановий розхід тканини, м» with before and after | `ProductionOrderHandlerTests.Update_records_every_changed_field_and_replans_fabric` |
| R-07 | Unconfirmed shipment | PRD-012-A7: a ticked «Фактично відвантажено» without a shipment is unconfirmed in card and list; a shipment clears it | `ProductionTrackingHandlerTests.Shipped_stage_without_a_shipment_is_unconfirmed_not_zero` |
| R-08 | Old shipment gets its pieces | PRD-012-A8: «Вказати кількість» confirms once, at most the item's pieces, the stage stays, the history has the line; the Manager cannot | `ProductionTrackingHandlerTests.An_old_shipment_gets_its_real_quantity_in_place_once` |
| R-09 | Old payments move | PRD-012-A9: a preview saves nothing; the import lists the payments with the transfer author and leaves nothing due; a repeat is unchanged; one bad row or a closed month saves nothing | `PayrollPaymentImportTests` |
| R-10 | Overuse against the whole plan | PRD-012-A10: a part cut in portions shows no overuse while the fact stays within the whole plan | `WarehouseItemReturnTests.Overuse_is_the_fact_above_the_whole_plan_even_when_cut_in_parts` |

## Endpoints, access and rate limits

| Operation | Page and action | Rate limit |
| --- | --- | --- |
| `recalculateProductionWork` POST `/api/production/orders/{id}/items/{itemId}/work/recalculate` | `work-log`, edit | global: a cheap signed-in write |
| `getProductionOrderPassports` GET `/api/production/orders/{id}/passports` | `production-orders`, view | global |
| `getProductionItemPassport` GET `/api/production/orders/{id}/items/{itemId}/passport` | `production-orders`, view | `Upload`: streams a PDF from the CDN |
| `returnItemFabric` POST `/api/warehouse/orders/{id}/items/{itemId}/fabric-returns` | `production-orders`, edit | global: a signed-in stock write with an operation id |
| `confirmProductionShipment` POST `/api/production/orders/{id}/items/{itemId}/shipments/confirm` | `production-orders`, edit (stages) | global: a cheap signed-in write guarded by the order version |
| `importPayrollPayments` POST `/api/production/payroll/payments/import?dryRun` | `payroll`, Admin | `HeavyOperation`: an import of up to 5000 rows |

No new page of «Права доступу»: each operation belongs to a page that already holds the related actions. No schema change: the movement kind is stored as text.

## File-role map

| Role | Files |
| --- | --- |
| Domain | `Production.Domain/Work/ProductionWork.cs` (`ChangeRate`), `Orders/ProductionOrder.cs` (`IsShipmentUnconfirmed`, `ConfirmShippedQuantity`, planned fabric line); `Warehouse.Domain/Stock/Movements/FabricMovement.cs` (`Return`), `StockPair.cs` (`Return`), `FabricStock.cs` (sign), `Plans/FabricItemPlan.cs` (`Rescale`) |
| Use cases | `Orders/Commands/ConfirmProductionShipment/`, `Payroll/Commands/ImportPayrollPayments/`, `Work/Commands/RecalculateProductionWork/`, `Work/Shared/WorkCards.cs`, `Payroll/Shared/PayrollSheets.cs`; `Passports/Queries/GetProductionOrderPassports/`, `Passports/Queries/GetProductionItemPassport/`, `Passports/Shared/ProductionPassports.cs`; `Orders/Queries/GetProductionOrders/` (item shipped and unconfirmed); `Stock/Commands/ReturnItemFabric/`, `Stock/Shared/Issues/ItemFabricFlow.cs`, `Stock/Shared/Plans/ItemPlans.cs`, `ItemFabricCards.cs`, `Facts/StockFacts.cs`, `Queries/GetFabricConsumption/`, `Queries/GetFabricMovements/FabricMovementLedger.cs` |
| Ports | `Abstractions/Sales/IProductionModelReader.cs` (`ReadPassportAsync`) over `Catalog.Contracts` `IProductPassportReader` |
| API | `Production.Api/Endpoints/Orders/ConfirmProductionShipment/`, `Endpoints/Payroll/ImportPayrollPayments/`, `Endpoints/Work/RecalculateProductionWork/`, `Endpoints/Passports/`; `Warehouse.Api/Endpoints/OrderItemFabric/ReturnItemFabric/` |
| Tests | `tests/UnitTests/Production/Work/ProductionWorkRateTests.cs`, `Production/Passports/ProductionPassportTests.cs`, `Warehouse/WarehouseItemReturnTests.cs`, `Production/Payroll/PayrollPaymentImportTests.cs`, changes in `Orders/ProductionTrackingHandlerTests.cs`, `Orders/ProductionOrderHandlerTests.cs`, the contract tests |

## Evidence

2026-12-14: `dotnet test tests/UnitTests/UnitTests.csproj` 1824 passed; `dotnet test tests/ArchitectureTests/ArchitectureTests.csproj` 161 passed; `python3 tools/docs/check_module_maps.py` passes; `openapi.json` regenerated by the Host.Api build.
2026-12-14 (client answers): `dotnet test tests/UnitTests/UnitTests.csproj` 1829 passed after the two contract counts; `ArchitectureTests` 161 and `HostApiTests` 106 passed; maps check passes.

## Residual risks

- An edit of a return may raise it above what the item got; the return form checks the limit, the generic edit only the sign.
- Old payments come from an export of the old «Цех» in the import format (`rows`: `legacyId`, `employeeName`, `month`, `paidOn`, `kind`, `amount`, `comment`, `at`, `voidedAt`, `voidReason`); the old database is not reachable from here.
- «План і факт» (WH-005) compares the issue packages and does not subtract returns yet.
