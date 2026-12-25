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
| WH-D71 | **Any actual usage lifts the whole booking of its item (client, 2026-12-24, sheet item 72).** Once a «Фактична витрата» of an item is saved, with any fabric and any metres, nothing of that item is booked, also when the plan has several fabrics of one role; other items keep theirs, and the stock loses only the metres entered. Voiding every row brings the booking back. The plan itself finds the part a row closes (`FabricItemPlan.Match`): the part it names; else the part of the same fabric and colour; else the only part nothing closed yet. When several are open nobody is asked. The match decides only what «Перенести план у витрату» still offers (`missing`). An issue by cutting (with a cut count) frees only the share it cut, as before. |
| WH-D72 | The plan of an item holds the stock only while its order is «Нове» and the item is not at «Завершено». The booking is counted on every read, so an item moved back to an earlier stage holds what was not written off again. Usage may still be recorded until the order is closed. |
| WH-D73 | A saved line without a part (the old «Цех», rows before WH-D71) counts as the fact of the planned part of its fabric, colour and layer and closes it (`FabricCoverage`); the data is not changed. Other layers stay outside the plan and never enter the overuse of a part (sheet items 40, 41). |
| WH-D74 | **The fact is shown by the fabric really used (client, 2026-12-24, sheet item 41).** A planned part counts only its own fabric, colour and layer. Every other pair is a row of `outside` with its own issued, returned and used metres: «Заміна» (`replaces`) when the plan has its layer, otherwise beyond the plan. A replacement closes what is left of the part it replaced; the rest is its overuse, so the overuse of the parts and the replacements adds up and one colour never hides another (`FabricItemFacts`). The purpose of a line is read the same way, so old «Додаткова» lines of a planned layer read as «Заміна»; the data is not changed. |
| WH-D75 | The kind of a movement is an enum in the contract. A client that lists the kinds fails its type check when a new one appears, instead of refusing the whole stock (the outage of 2026-12-24 after the first `Return`). |

## Compatibility

`issuedQuantity` becomes nullable and `usedOn` and `lines[].movements` are added; an old client keeps working. `outside` is added to the card (WH-D74); `kind` keeps its values and becomes an enum (WH-D75).

## Tests

- `tests/UnitTests/Warehouse/WarehouseIssueByCuttingTests.cs` — `Actual_usage_spends_the_chosen_pairs_on_their_own_days_and_keeps_the_plan`, `Correcting_an_actual_usage_row_changes_the_same_movement_and_spends_nothing_twice`, `A_cut_count_when_given_must_be_positive`.
- `tests/UnitTests/Warehouse/Stock/WarehouseUsageBookingTests.cs` — WH-D71, WH-D72, WH-D73, WH-D74.
