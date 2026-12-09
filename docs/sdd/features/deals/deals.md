# Deals «Угоди»

«Менеджер сервісу → Угоди»: every deal (agreement) Brevi had in KeepinCRM, archived ones too, with its client of «Контрагенти › Клієнти», stage, funnel, responsible manager, total, result, dates and lines. Deals are read-only in Brevi for now; «Оновити з KeepinCRM» brings in new and changed agreements. The import is temporary: it is removed when KeepinCRM is switched off, the deals stay. [SDD](../../specs/deals/001-deals-from-keepincrm/README.md), [ADR-0022](../../architecture/decisions/0022-deals-module.md), [contract](../../contracts/openapi.json), [tables](../../architecture/data-model/deals.md). Access: page `deals` (view = list and card, edit = «Оновити з KeepinCRM»); defaults: Admin view and edit, Manager view; the Director always passes.

| Use case | HTTP | operationId | Access |
| --- | --- | --- | --- |
| `GetDeals` | GET `/api/deals?page&pageSize&search&stage&customerId` | `getDeals` | View |
| `GetDeal` | GET `/api/deals/{id}` | `getDeal` | View |
| `ImportDealsFromKeepinCrm` | POST `/api/deals/keepincrm-import` | `importDealsFromKeepinCrm` | Edit, rate limit `HeavyOperation` |

## Code structure

```text
src/Modules/Deals/
  Deals.Domain/Deals.Domain/Deals/
    Deal.cs, DealLine.cs, DealId.cs, DealErrors.cs   # aggregate: details, total, lines (≤ 500), Version
    ValueObjects/   # DealDetails, DealCustomer, DealTotal (currency, kopecks), DealLineContent
    KeepinCrm/      # KeepinCrmAgreementId, Deal.KeepinCrm.cs: ImportFromKeepinCrm, RefreshFromKeepinCrm (changed or not)
  Deals.Application/Deals.Application/
    Abstractions/            # IDealsDbContext, IDealRepository; KeepinCrm/: agreement source, customer lookup (lock: shared IKeepinCrmReadLock)
    Features/Deals/Commands/ImportDealsFromKeepinCrm/   # handler (lock, read all, one lookup, upsert, one save); Source/: agreement model, mapper
    Features/Deals/Queries/{GetDeals,GetDeal}/          # list with search, stage, client; card with lines; validators
  Deals.Infrastructure/Deals.Infrastructure/
    Persistence/                 # DealsDbContext (schema deals), configurations, repository, migrations
    Integrations/KeepinCrm/      # GET /agreements?page=N on the shared KeepinCrmPageClient (BuildingBlocks), tolerant parser, options
    Adapters/Counterparties/     # KeepinCrmCustomerLookup over Counterparties.Contracts ICustomerDirectory
  Deals.Api/Deals.Api/
    Endpoints/
      Deals/                     # /api/deals, one <UseCase>/ folder each: GetDeals, GetDeal, ImportDealsFromKeepinCrm
    Access/DealsAccess.cs        # access:deals
```

## Tests

`dotnet test tests/UnitTests/UnitTests.csproj --filter UnitTests.Deals` (domain, mapper, parser, HTTP source, import handler, queries, validators, contract and access); `tests/IntegrationTests` `DealsPersistenceTests` (migration, upsert on PostgreSQL, unique agreement id); `tests/ArchitectureTests` `DealsDependencyTests`; `tests/HostApiTests` endpoint snapshot.
