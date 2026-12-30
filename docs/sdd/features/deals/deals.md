# Deals «Угоди»

«Менеджер сервісу → Угоди»: deals with their client of «Контрагенти › Клієнти», stage from «Етапи угод», funnel, responsible employee, total, retro bonus and the sum the manager's salary is counted from (total without the retro bonus), result, dates and lines. A deal is made in Brevi («Нова угода» on «Угоди» or on the client card, client required) or imported from KeepinCRM («Оновити з KeepinCRM», archived agreements too); every deal is edited and can be deleted in Brevi (hidden, with a warning when other modules link records to it), and an edited or deleted imported deal is no longer overwritten or brought back by the import. The import is temporary: it is removed when KeepinCRM is switched off, the deals stay. SDD [DEAL-001](../../specs/deals/001-deals-from-keepincrm/README.md) (import, list, card) [DEAL-002](../../specs/deals/002-deal-create-edit/README.md) (create, edit) and [DEAL-003](../../specs/deals/003-deal-retro-bonus-stages-staff-delete/README.md) (retro bonus, stage list, responsible employee, delete), [ADR-0022](../../architecture/decisions/0022-deals-module.md), [contract](../../contracts/openapi.json), [tables](../../architecture/data-model/deals.md). Access: page `deals` (view = list, card, options and links, create = «Нова угода», edit = «Редагувати», «Етапи угод» and «Оновити з KeepinCRM», delete = «Видалити»); defaults: Admin all four, Manager view, create and edit; the Director always passes.

«Дата передоплати» marks a deal as a sale: the first mark also makes it the opening date unless another one is sent, and «Продажі за місяць» of «Робочий стіл» counts prepaid deals by the Kyiv month they were opened in, without the retro bonus ([DEAL-004](../../specs/deals/004-deal-prepayment-month-sales/README.md); `DealSaleRule`, `Features/Sales/`, `Endpoints/Sales/`, `MonthSalesTests`). The managers' salary takes the same deals through `Deals.Contracts` `IDealSalesReader`.

A deal may name the client's legal entity (`legalEntityId`, optional): it keeps the entity's name and code as they were when chosen and is found by them ([CP-004](../../specs/counterparties/004-customer-legal-entities/README.md) R-05; `DealLegalEntity`, `Commands/Shared/DealClients.cs`, `DealLegalEntityTests`).

| Use case | HTTP | operationId | Access |
| --- | --- | --- | --- |
| `GetDeals` | GET `/api/deals?page&pageSize&search&stage&customerId&responsibleUserId&openedFrom&openedTo` | `getDeals` | View; `responsibleUserId` keeps one employee's deals, including KeepinCRM deals that still carry only the employee's name (same words in any order; a name two employees share matches no one), `openedFrom`/`openedTo` (dates, Kyiv days, both included, `openedTo` not before `openedFrom`) the deals opened in that period, all filters combine and `totals` follows them; `customerId` lists the client card's deals: the client, clients merged into it, and KeepinCRM deals without a client whose name is the card's (`IDealCustomerLookup.FindLinkAsync`); `totals` gives the count and sum of every deal of the filter by currency for «Фінанси» |
| `GetDealOptions` | GET `/api/deals/options` | `getDealOptions` | View |
| `GetDeal` | GET `/api/deals/{id}` | `getDeal` | View |
| `CreateDeal` | POST `/api/deals` (`requestId`) | `createDeal` | Create |
| `EditDeal` | PUT `/api/deals/{id}` (`version`) | `editDeal` | Edit |
| `DeleteDeal` | DELETE `/api/deals/{id}?version=` | `deleteDeal` | Delete |
| `GetDealLinks` | GET `/api/deals/{id}/links` | `getDealLinks` | View |
| `SaveDealStages` | PUT `/api/deals/stages` | `saveDealStages` | Edit |
| `GetMonthSales` | GET `/api/deals/sales?month=yyyy-MM` | `getMonthSales` | View |
| `ImportDealsFromKeepinCrm` | POST `/api/deals/keepincrm-import` | `importDealsFromKeepinCrm` | Edit, rate limit `HeavyOperation` |

## Code structure

```text
src/Modules/Deals/
  Deals.Domain/Deals.Domain/Deals/
    Deal.cs, DealLine.cs, DealErrors.cs (DealId: shared kernel)   # aggregate: details, total, lines (≤ 500), Version
    Deal.Editing.cs # Create (client required, request key), Edit (replace, no-op, version)
    Deal.Deleting.cs # Delete: DeletedAt, hidden by a query filter, kept for the import
    ValueObjects/   # DealDetails (+ retro bonus 0..total), DealCustomer, DealResponsible (UserId + name), DealTotal, DealLineContent (+ Priced)
    KeepinCrm/      # KeepinCrmAgreementId, KeepinCrmDealRefresh, Deal.KeepinCrm.cs: import, refresh, KeepinCrmSyncedVersion, responsible link
  Deals.Domain/Deals.Domain/Stages/   # DealStage aggregate («Етапи угод»): CleanList, Allows, DealStageErrors
  Deals.Domain/Deals.Domain/Sales/    # DealSaleRule: which deal is a sale, else why not (DealSaleExclusion)
  Deals.Contracts/Deals.Contracts/Sales/   # IDealSalesReader: the deals of a month for the managers' salary
  Deals.Contracts/Deals.Contracts/Links/   # IDealLinkCounter port + DealLinkCount: modules that link records to a deal
  Deals.Application/Deals.Application/
    Abstractions/            # IDealsDbContext, IDealRepository; Counterparties/: IDealCustomerLookup; Identity/: IDealStaffLookup; KeepinCrm/: agreement source, customer lookup (lock: shared IKeepinCrmReadLock)
    Features/Deals/Commands/{CreateDeal,EditDeal,DeleteDeal}/   # requestId replay and race, version, client rules; delete by version
    Features/Deals/Commands/Shared/                     # DealInput, DealInputValidator, DealDraft (sums from lines), DealChoices (stage from the list, active employee)
    Features/Stages/Commands/SaveDealStages/            # «Етапи угод»: replace the ordered list
    Features/Deals/Commands/ImportDealsFromKeepinCrm/   # handler (lock, read all, one lookup, upsert, one save, skip changed or deleted in Brevi, add new stages); Source/: agreement model, mapper
    Features/Deals/Shared/                              # name → employee matcher (import and list) and the «Відповідальний» filter
    Features/Deals/Queries/{GetDeals,GetDeal,GetDealOptions,GetDealLinks}/   # list; card (DealCards projection, shared with the commands); employees, funnels, stage list; linked records
    Features/Sales/Queries/{GetMonthSales,GetMonthDeals}/, Shared/   # year bars, managers, the month's sales; every deal of a month for the contract
  Deals.Infrastructure/Deals.Infrastructure/
    Persistence/                 # DealsDbContext (schema deals), configurations, repository, migrations
    Integrations/KeepinCrm/      # GET /agreements?page=N on the shared KeepinCrmPageClient (BuildingBlocks), tolerant parser, options
    Adapters/Counterparties/     # KeepinCrmCustomerLookup and DealCustomerLookup over Counterparties.Contracts ICustomerDirectory
    Adapters/Identity/           # DealStaffLookup over Identity.Contracts IStaffDirectory (active Manager or Admin)
  Deals.Api/Deals.Api/
    Endpoints/
      Deals/                     # /api/deals, one <UseCase>/ folder each: GetDeals, GetDealOptions, GetDeal, GetDealLinks, CreateDeal, EditDeal, DeleteDeal, SaveDealStages, ImportDealsFromKeepinCrm
      Sales/                     # /api/deals/sales: GetMonthSales
    Access/DealsAccess.cs        # access:deals
```

## Tests

`dotnet test tests/UnitTests/UnitTests.csproj --filter UnitTests.Deals` (domain incl. `DealEditingTests` and `DealRetroBonusStagesDeleteTests`, mapper, parser, HTTP source, import handler, `Editing/` create, edit, delete, stage list and staff handlers, queries, validators, contract and access); `tests/IntegrationTests` `DealsPersistenceTests` (migrations, upsert on PostgreSQL, unique agreement id, create once per request, edit kept by the import, delete not undone by the import, stage list filled by the migration); `MonthSalesPersistenceTests` (Kyiv month borders); `tests/ArchitectureTests` `DealsDependencyTests`; `tests/HostApiTests` endpoint snapshot.
