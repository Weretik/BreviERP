# DEAL-003 — «Угоди»: retro bonus, stage list, responsible employee, delete

**Status:** implemented 2026-12-14 (branch `feat/deal-retro-bonus-stages`, both repositories). **Date:** 2026-12-14. **Module:** Deals (schema `deals`). **Source:** the client's answers (Юлія Миколаївна, e-mail of 2026-12-14) to the open questions of [DEAL-002](../002-deal-create-edit/README.md): п. 5 retro bonus, п. 6 stage only from a list, п. 7 responsible is a Brevi employee, п. 8 delete with a confirmation and a warning about linked records. **Owner decision:** 2026-12-14, full cycle. **Frontend:** brevi-web «Угоди», same branch name. Replaces DEAL-002 D5 and D6.

## Decisions

- **D1 Retro bonus.** A deal has `retroBonus` (≥ 0, not above the deal's sum, in the deal's currency, 0 by default). The sum the manager's salary is counted from is `salaryBase = total − retroBonus`; the full sum stays as it is and is shown separately. Brevi has no manager payroll yet: the field and `salaryBase` are kept and shown on the card and the list, ready for it. KeepinCRM has no such field: the import writes 0, and a deal whose retro bonus was set in Brevi is a deal changed in Brevi (DEAL-002 D4), so the import never resets it. The other new fields the client will list later are a separate change.
- **D2 Stage list «Етапи угод».** Stages are an ordered list of names (`DealStage`, its own aggregate) edited in «Етапи угод» on «Угоди» with the right Edit. The form offers only these stages (no typing). Create and edit accept an empty stage, a stage of the list, or, on edit, the stage the deal already has (an imported deal keeps its KeepinCRM stage until it is changed); anything else is 400 «Оберіть етап зі списку.». The migration fills the list from the stages already used, sorted by name. The import appends a stage it has not seen to the end of the list, so the filter and the form know every stage in use. Removing or renaming a stage in the list does not change deals (they keep the name as a snapshot). Funnel stays text.
- **D3 Responsible is an employee.** A deal keeps `responsibleUserId` (a Brevi staff account, active, role Manager or Admin, through `Identity.Contracts` `IStaffDirectory`) and the name as a snapshot. The form offers these employees; the card and the client card tab show the name. On edit the same employee keeps the snapshot even if blocked later; no employee chosen keeps an imported KeepinCRM name that was never linked, and clears a linked one. The import links a KeepinCRM responsible to the employee whose name has the same words (case, spaces, word order and the kind of apostrophe ignored; a name two employees share links no one; the admin form also opens such a deal with that employee, правка 27 of 19.12.2026); on a deal changed in Brevi it only fills a missing link of the same name and leaves the rest.
- **D4 Delete.** `DELETE /api/deals/{id}?version=` with the right Delete (new on the page; defaults: Admin yes, Manager no). The deal is hidden, not erased (`DeletedAt`): the import sees it and does not bring it back (counted as `deletedInBrevi`). Before the confirmation the admin reads `GET /api/deals/{id}/links`: other modules declare linked records through the port `IDealLinkCounter` of `Deals.Contracts` (ADR-0019); the dialog warns «До угоди прив'язано: …» when any count is above zero. Today no module links payments or production orders to a deal, so the list is empty and the dialog is a plain confirmation; a module that starts linking implements the port and the warning appears. Deleting a deal never deletes linked records.
- **D5 Rights.** Page `deals`: View, Create, Edit, Delete. «Етапи угод» = Edit. Defaults: Admin all four, Manager View, Create, Edit; a role saved earlier gets the defaults too (`DefaultsForSavedRoles`).

## Rules

- **R-01** `DealInput` gains `retroBonus` (default 0) and `responsibleUserId` instead of `responsibleName`. Retro bonus < 0 → 400 «Ретробонус не може бути від'ємним.»; above the sum → 400 «Ретробонус не може бути більшим за суму угоди.».
- **R-02** The card (`getDeal`), the list row and the answers of create and edit give `retroBonus`, `salaryBase` and `responsibleUserId`.
- **R-03** An unknown or blocked employee chosen anew → 404 «Відповідального не знайдено або він заблокований.».
- **R-04** Stage check by D2: 400 «Оберіть етап зі списку.».
- **R-05** `GET /api/deals/options` gives `responsibles: [{ id, name }]` (active Manager and Admin, by name), `funnelNames` (in use) and `stageNames` (the list, in order).
- **R-06** `PUT /api/deals/stages` with `{ names[] }` replaces the list: trimmed, empty removed, duplicates (case ignored) → 400 «Етапи не можуть повторюватися.», each ≤ 300, at most 100. Answer: the saved list.
- **R-07** Delete by D4: stale version → 409; unknown or already deleted → 404; 204 on success. A deleted deal is gone from the list, the card, the client card tab and the options. The import counts it as `deletedInBrevi` and changes nothing.
- **R-08** `GET /api/deals/{id}/links` → `[{ kind, label, count }]`, only kinds with a count above zero.

## Scenarios

- **SC-01** A manager types a retro bonus of 1 000 on a deal of 10 000: the card shows «Сума угоди 10 000» and «Сума для зарплати 9 000».
- **SC-02** The stage field is a list; an admin adds «Узгодження макету» in «Етапи угод», and it is offered at once.
- **SC-03** «Відповідальний» offers the managers and admins of Brevi; the chosen name is on the card and on the client card tab.
- **SC-04** An admin deletes a deal: a confirmation, then it disappears from «Угоди» and from the client card; «Оновити з KeepinCRM» does not bring it back.
- **SC-05** A manager without Delete sees no «Видалити»; the API answers 403.

## HTTP

| Method, route | operationId | Access | Body / answer |
| --- | --- | --- | --- |
| POST `/api/deals`, PUT `/api/deals/{id}` | `createDeal`, `editDeal` | Create, Edit | + `retroBonus`, `responsibleUserId` (no `responsibleName`) |
| GET `/api/deals/options` | `getDealOptions` | View | `{ responsibles[{id,name}], funnelNames[], stageNames[] }` |
| PUT `/api/deals/stages` | `saveDealStages` | Edit | `{ names[] }` → `{ names[] }` |
| DELETE `/api/deals/{id}?version=` | `deleteDeal` | Delete | 204; 404; 409 |
| GET `/api/deals/{id}/links` | `getDealLinks` | View | `[{ kind, label, count }]` |

**Rate limit decision:** all are cheap signed-in calls of one deal or a short list: the global soft limit is enough ([rate limit rules](../../../standards/rate-limit-rules.md)).

**Idempotency decision:** delete is guarded by `Version` and is a no-op on a deleted deal (404 on repeat, nothing written twice). Saving the stage list is a whole replace: a repeat writes the same list. Create keeps its `requestId` (DEAL-002 R-02).

## Data (schema `deals`)

Migration `AddDealRetroBonusStagesStaff`: `Deals.RetroBonus numeric(18,2) not null default 0`, `Deals.ResponsibleUserId int null` (index), `Deals.DeletedAt timestamptz null`; table `DealStages (Id uuid pk, Name varchar(300) unique, Position int)` (names are unique with case ignored by `DealStage.CleanList`; the index is the race guard); backfill of `DealStages` from the distinct `StageName` of deals. Additive and compatible with the previous release. Deleted deals are hidden by an EF query filter; the import and the request-id lookup read past it.

## Design

| Layer | Path (under `src/Modules/Deals/`) | Responsibility |
| --- | --- | --- |
| Domain | `Deals/ValueObjects/DealResponsible.cs`, `DealDetails` (+retro bonus), `Deals/Deal.Deleting.cs`, `Stages/` (`DealStage`, `DealStageId`, `DealStageErrors`) | Rules D1–D4 |
| Application | `Abstractions/Identity/IDealStaffLookup`, `Features/Deals/Commands/DeleteDeal`, `Features/Deals/Queries/GetDealLinks`, `Features/Stages/Commands/SaveDealStages`, `Shared/DealDraft` (stage and staff checks) | Use cases |
| Contracts | `Links/IDealLinkCounter`, `DealLinkCount` | Port for modules that link records to a deal |
| Infrastructure | `Adapters/Identity/DealStaffLookup`, `DealStageConfiguration`, query filter | Persistence and adapters |
| Api | `Endpoints/Deals/DeleteDeal`, `GetDealLinks`, `SaveDealStages` | HTTP |

## Tasks

1. Tests first: domain (retro bonus, delete, stage), handlers (create/edit with stage and staff, delete, links, save stages, import skip/link), validators, contract and access tests.
2. Domain, application, infrastructure, migration, API, OpenAPI.
3. Admin: retro bonus and salary sum, stage select, employee select, «Етапи угод» drawer, «Видалити» with the confirmation.
4. One audit; maps and feature docs.

## Open

- The full list of other new fields: the client will send it (п. 5).
- Manager payroll does not exist in Brevi yet; `salaryBase` is ready for it.
