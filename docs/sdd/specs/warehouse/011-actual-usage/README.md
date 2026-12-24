# WH-011: «Фактична витрата» of a production task item

**Status:** implemented 2026-12-21 (client item 39 of the acceptance sheet, owner «начинай делать доработки и правки», 2026-12-21). **Module:** Warehouse, schema `warehouse` (no schema change). Follows [WH-004](../004-issue-by-cutting/README.md). Frontend: brevi-web, «Тканина» of a task item.

## Scope

In: `createFabricIssue` and `issueFabricToItem` take no cut count and a day on every line; the «Тканина» card of an item lists the movements of every issue line ([contract](../../../contracts/openapi.json)). Access pages unchanged: the same action as «Видати тканину» (`access:production-orders`, head of the workshop and Admin write).

Out: the plan and how it is saved ([WH-004](../004-issue-by-cutting/README.md)); returns ([PRD-012](../../production/012-task-fabric-work-print/README.md)); spending below the balance stays refused.

## Rules

| Id | Rule |
| --- | --- |
| WH-D69 | The head of the workshop records what was really used on a task item: rows of a pair the stock holds (any fabric and colour, not only the planned ones), metres and the day. A row may name the planned part it replaces («заміна») or none (WH-D71); the planned pair is «планова». Each row is spent at once as an «Видача» movement on its own day, tied to the order and the item; no roll is issued in advance. `issuedQuantity` is optional: without it the planned part is compared with its whole plan, and the plan itself never changes. `lines[].usedOn` is the day of a row (null: `issuedOn`); the package date is the earliest day. |
| WH-D70 | A row is corrected or removed through its movement: `editFabricMovement` (day, metres, another held pair) and `voidFabricMovement` with the `revision` the card gives. The same movement changes, with a revision, so nothing is spent twice; the operation id makes a repeated form a replay. |
| WH-D71 | **Any actual usage lifts the booking (owner and client, 2026-12-23/24, sheet item 72).** Without a cut count the plan itself finds the part a row closes (`FabricItemPlan.Match`): the part it names; else the part of the same fabric and colour; else the only part nothing closed yet, as its replacement. A row that says its role (`layer`) closes only a part of that role, so lining never becomes the fact of the main fabric. When several parts are open nobody is asked: the row is spent without a part and their booking stays until their own usage or WH-D72. The first row of a part frees its whole booking, even with fewer metres than planned. An issue by cutting is unchanged. |
| WH-D72 | The plan of an item holds the stock only while its order is «Нове» and the item is not at «Завершено». The booking is counted on every read, so an item moved back to an earlier stage holds what was not written off again. Usage may still be recorded until the order is closed. |
| WH-D73 | A saved line without a part (the old «Цех», rows before WH-D71) counts as the fact of the planned part of its fabric, colour and layer and closes it (`FabricCoverage`); the data is not changed. Other layers stay outside the plan and never enter the overuse of a part (sheet items 40, 41). A returned pair that only replaced a part comes off that part. |

## Compatibility

`issuedQuantity` becomes nullable and `usedOn` and `lines[].movements` are added; an old client keeps working.

## Tests

- `tests/UnitTests/Warehouse/WarehouseIssueByCuttingTests.cs` — `Actual_usage_spends_the_chosen_pairs_on_their_own_days_and_keeps_the_plan`, `Correcting_an_actual_usage_row_changes_the_same_movement_and_spends_nothing_twice`, `A_cut_count_when_given_must_be_positive`.
- `tests/UnitTests/Warehouse/Stock/WarehouseUsageBookingTests.cs` — WH-D71, WH-D72, WH-D73.
