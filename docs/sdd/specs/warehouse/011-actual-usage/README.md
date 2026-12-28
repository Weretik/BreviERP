# WH-011: «Фактична витрата» of a production task item

**Status:** implemented 2026-12-21 (client item 39 of the acceptance sheet, owner «начинай делать доработки и правки», 2026-12-21). **Module:** Warehouse, schema `warehouse` (`FabricIssues.UsedProducts` since WH-D78). Follows [WH-004](../004-issue-by-cutting/README.md). Frontend: brevi-web, «Тканина» of a task item.

## Scope

In: `createFabricIssue` and `issueFabricToItem` take no cut count and a day on every line; the «Тканина» card of an item lists the movements of every issue line ([contract](../../../contracts/openapi.json)). Access pages unchanged: the same action as «Видати тканину» (`access:production-orders`, head of the workshop and Admin write).

Out: the plan and how it is saved ([WH-004](../004-issue-by-cutting/README.md)); returns ([PRD-012](../../production/012-task-fabric-work-print/README.md)); spending below the balance stays refused.

## Rules

| Id | Rule |
| --- | --- |
| WH-D69 | The head of the workshop records what was really used on a task item: rows of a pair the stock holds (any fabric and colour, not only the planned ones), metres and the day. A row may name the planned part it replaces («заміна») or none (WH-D71); the planned pair is «планова». Each row is spent at once as an «Видача» movement on its own day, tied to the order and the item; no roll is issued in advance. `issuedQuantity` is optional: without it the planned part is compared with its whole plan, and the plan itself never changes. `lines[].usedOn` is the day of a row (null: `issuedOn`); the package date is the earliest day. |
| WH-D70 | A row is corrected or removed through its movement: `editFabricMovement` (day, metres, another held pair) and `voidFabricMovement` with the `revision` the card gives. The same movement changes, with a revision, so nothing is spent twice; the operation id makes a repeated form a replay. |
| WH-D71 | **Any actual usage lifts the whole booking of its item (client, 2026-12-24, sheet item 72).** Once a «Фактична витрата» of an item is saved, with any fabric and any metres, nothing of that item is booked, also when the plan has several fabrics of one role; other items keep theirs, and the stock loses only the metres entered. Voiding every row brings the booking back. The plan itself finds the part a row closes (`FabricItemPlan.Match`): the part it names; else the part of the same fabric and colour; else the only part nothing closed yet. When several are open nobody is asked. The match decides only what «Перенести план у витрату» still offers (`missing`, WH-D77). An issue by cutting (with a cut count) frees only the share it cut, as before. |
| WH-D72 | The plan of an item holds the stock only while its order is «Нове» and the item is not at «Завершено». The booking is counted on every read, so an item moved back to an earlier stage holds what was not written off again. Usage may still be recorded until the order is closed. |
| WH-D73 | A saved line without a part (the old «Цех», rows before WH-D71) counts as the fact of the planned part of its fabric, colour and layer and, when it was issued by cutting, closes it whole (`FabricCoverage`); the data is not changed. Other layers stay outside the plan and never enter the overuse of a part (sheet items 40, 41). |
| WH-D74 | **The fact is shown by the fabric really used (client, 2026-12-24, sheet item 41).** A planned part counts only its own fabric, colour and layer. Every other pair is a row of `outside` with its own issued, returned and used metres: «Заміна» (`replaces`) when the plan has its layer, otherwise beyond the plan. A replacement closes what is left of the part it replaced; the rest is its overuse, so the overuse of the parts and the replacements adds up and one colour never hides another (`FabricItemFacts`). The purpose of a line is read the same way, so old «Додаткова» lines of a planned layer read as «Заміна»; the data is not changed. |
| WH-D75 | The kind of a movement is an enum in the contract. A client that lists the kinds fails its type check when a new one appears, instead of refusing the whole stock (the outage of 2026-12-24 after the first `Return`). |
| WH-D76 | **Lining and insulation are never the fact of the main fabric (client, 2026-12-26, sheet item 41).** WH-D74 took a line without a role for the main fabric, so 17,2 m of lining and 34 m of insulation became «заміна» and a false overuse of 50,89 m. The role of a used fabric (`FabricRoles`) is the one the plan gives this fabric; else lining or insulation by the name in «Тканини» when the line names no role or the «Верх» the form offers first; else the role stated; else the role of the part it names. When nothing tells it, the fabric is beyond the plan, not a replacement. It is read this way for saved lines too; the data is not changed. |
| WH-D77 | **The plan offers what is not written off yet (client, 2026-12-26, sheet item 67).** A row of «Фактична витрата» closes only its own metres of the part it is for, a named replacement included: 0,25 of 10 m leave 9,75 m in `missing`, a part written off whole leaves nothing. A return does not open the part again. The rest is offered, never booked (WH-D71). An issue by cutting still closes the share of the products cut. |
| WH-D78 | **«Кількість виробів цього списання» (client, 2026-12-26, sheet item 75).** A «Фактична витрата» says how many products its fabric went to: `usedProducts`, one number for the whole record, from 1 to the quantity of the item, saved with it. Each planned part is compared with P × n / N of these products (`comparison`, the plan kept on the line): only its own fabric and colour, only when it was written off, never a replacement. It is apart from `issuedQuantity` of an issue by cutting on purpose: it changes neither the booking (WH-D71), nor the rest of the plan (WH-D77), nor the stock, nor «Розкроєно», nor «План і факт» (colours of the same products are often recorded in several usages, so the counts do not add up). Older records have none and no comparison. The admin requires it; the API accepts null, so the admin of the previous release keeps working. |

## Compatibility

`issuedQuantity` becomes nullable and `usedOn` and `lines[].movements` are added; an old client keeps working. `outside` is added to the card (WH-D74); `kind` keeps its values and becomes an enum (WH-D75). `usedProducts` is added to the request and to an issue of the card (WH-D78).

## Tests

- `tests/UnitTests/Warehouse/WarehouseIssueByCuttingTests.cs` — `Actual_usage_spends_the_chosen_pairs_on_their_own_days_and_keeps_the_plan`, `Correcting_an_actual_usage_row_changes_the_same_movement_and_spends_nothing_twice`, `A_cut_count_when_given_must_be_positive`.
- `tests/UnitTests/Warehouse/Stock/Usage/WarehouseUsageBookingTests.cs` — WH-D71, WH-D72, WH-D73, WH-D74.
- `tests/UnitTests/Warehouse/Stock/Usage/WarehouseUsageLayerTests.cs` — WH-D76, WH-D77.
- `tests/UnitTests/Warehouse/Stock/Usage/WarehouseUsageProductsTests.cs` — WH-D78.
