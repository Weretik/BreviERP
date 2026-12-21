# WH-011: «Фактична витрата» of a production task item

**Status:** implemented 2026-12-21 (client item 39 of the acceptance sheet, owner «начинай делать доработки и правки», 2026-12-21). **Module:** Warehouse, schema `warehouse` (no schema change). Follows [WH-004](../004-issue-by-cutting/README.md). Frontend: brevi-web, «Тканина» of a task item.

## Scope

In: `createFabricIssue` and `issueFabricToItem` take no cut count and a day on every line; the «Тканина» card of an item lists the movements of every issue line ([contract](../../../contracts/openapi.json)). Access pages unchanged: the same action as «Видати тканину» (`access:production-orders`, head of the workshop and Admin write).

Out: the plan and how it is saved ([WH-004](../004-issue-by-cutting/README.md)); returns ([PRD-012](../../production/012-task-fabric-work-print/README.md)); spending below the balance stays refused.

## Rules

| Id | Rule |
| --- | --- |
| WH-D69 | The head of the workshop records what was really used on a task item: rows of a pair the stock holds (any fabric and colour, not only the planned ones), metres and the day. A row may name the planned part it replaces («заміна») or none («додаткова»); the planned pair is «планова». Each row is spent at once as an «Видача» movement on its own day, tied to the order and the item; no roll is issued in advance. `issuedQuantity` is optional: without it the planned part is compared with its whole plan, and the plan itself never changes. `lines[].usedOn` is the day of a row (null: `issuedOn`); the package date is the earliest day. |
| WH-D70 | A row is corrected or removed through its movement: `editFabricMovement` (day, metres, another held pair) and `voidFabricMovement` with the `revision` the card gives. The same movement changes, with a revision, so nothing is spent twice; the operation id makes a repeated form a replay. |

## Compatibility

`issuedQuantity` becomes nullable and `usedOn` and `lines[].movements` are added; an old client keeps working.

## Tests

- `tests/UnitTests/Warehouse/WarehouseIssueByCuttingTests.cs` — `Actual_usage_spends_the_chosen_pairs_on_their_own_days_and_keeps_the_plan`, `Correcting_an_actual_usage_row_changes_the_same_movement_and_spends_nothing_twice`, `A_cut_count_when_given_must_be_positive`.
