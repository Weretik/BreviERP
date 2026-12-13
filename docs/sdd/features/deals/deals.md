# Deals «Угоди»

«Менеджер сервісу → Угоди»: deals with their client of «Контрагенти › Клієнти», stage, funnel, responsible manager, total, result, dates and lines. A deal is made in Brevi («Нова угода» on «Угоди» or on the client card, client required) or imported from KeepinCRM («Оновити з KeepinCRM», archived agreements too); every deal is edited in Brevi, and an edited imported deal is no longer overwritten by the import. The import is temporary: it is removed when KeepinCRM is switched off, the deals stay. SDD [DEAL-001](../../specs/deals/001-deals-from-keepincrm/README.md) (import, list, card) and [DEAL-002](../../specs/deals/002-deal-create-edit/README.md) (create, edit), [ADR-0022](../../architecture/decisions/0022-deals-module.md), [contract](../../contracts/openapi.json), [tables](../../architecture/data-model/deals.md). Access: page `deals` (view = list, card and options, create = «Нова угода», edit = «Редагувати» and «Оновити з KeepinCRM»); defaults: Admin and Manager view, create and edit; the Director always passes.

| Use case | HTTP | operationId | Access |
| --- | --- | --- | --- |
| `GetDeals` | GET `/api/deals?page&pageSize&search&stage&customerId` | `getDeals` | View |
| `GetDealOptions` | GET `/api/deals/options` | `getDealOptions` | View |
| `GetDeal` | GET `/api/deals/{id}` | `getDeal` | View |
| `CreateDeal` | POST `/api/deals` (`requestId`) | `createDeal` | Create |
| `EditDeal` | PUT `/api/deals/{id}` (`version`) | `editDeal` | Edit |
| `ImportDealsFromKeepinCrm` | POST `/api/deals/keepincrm-import` | `importDealsFromKeepinCrm` | Edit, rate limit `HeavyOperation` |

## Code structure

```text
src/Modules/Deals/
  Deals.Domain/Deals.Domain/Deals/
    Deal.cs, DealLine.cs, DealId.cs, DealErrors.cs   # aggregate: details, total, lines (≤ 500), Version
    Deal.Editing.cs # Create (client required, request key), Edit (replace, no-op, version)
    ValueObjects/   # DealDetails, DealCustomer, DealTotal (currency, kopecks), DealLineContent (+ Priced: quantity × price)
    KeepinCrm/      # KeepinCrmAgreementId, KeepinCrmDealRefresh, Deal.KeepinCrm.cs: import, refresh, KeepinCrmSyncedVersion
  Deals.Application/Deals.Application/
    Abstractions/            # IDealsDbContext, IDealRepository; Counterparties/: IDealCustomerLookup; KeepinCrm/: agreement source, customer lookup (lock: shared IKeepinCrmReadLock)
    Features/Deals/Commands/{CreateDeal,EditDeal}/      # requestId replay and race, version, client rules
    Features/Deals/Commands/Shared/                     # DealInput, DealInputValidator, DealDraft (sums from lines)
    Features/Deals/Commands/ImportDealsFromKeepinCrm/   # handler (lock, read all, one lookup, upsert, one save, skip changed in Brevi); Source/: agreement model, mapper
    Features/Deals/Queries/{GetDeals,GetDeal,GetDealOptions}/   # list; card (DealCards projection, shared with the commands); names in use
  Deals.Infrastructure/Deals.Infrastructure/
    Persistence/                 # DealsDbContext (schema deals), configurations, repository, migrations
    Integrations/KeepinCrm/      # GET /agreements?page=N on the shared KeepinCrmPageClient (BuildingBlocks), tolerant parser, options
    Adapters/Counterparties/     # KeepinCrmCustomerLookup and DealCustomerLookup over Counterparties.Contracts ICustomerDirectory
  Deals.Api/Deals.Api/
    Endpoints/
      Deals/                     # /api/deals, one <UseCase>/ folder each: GetDeals, GetDealOptions, GetDeal, CreateDeal, EditDeal, ImportDealsFromKeepinCrm
    Access/DealsAccess.cs        # access:deals
```

## Tests

`dotnet test tests/UnitTests/UnitTests.csproj --filter UnitTests.Deals` (domain incl. `DealEditingTests`, mapper, parser, HTTP source, import handler, `Editing/` create and edit handlers, queries, validators, contract and access); `tests/IntegrationTests` `DealsPersistenceTests` (migrations, upsert on PostgreSQL, unique agreement id, create once per request, edit kept by the import); `tests/ArchitectureTests` `DealsDependencyTests`; `tests/HostApiTests` endpoint snapshot.
