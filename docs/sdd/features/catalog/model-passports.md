# Model passports («Паспорти моделей»)

**Module:** Catalog, with the Media library for the files. [SDD CAT-020](../../specs/catalog/020-model-passports/README.md), [contract](../../contracts/openapi.json).

Every sewing model has one PDF passport. The PDF is a document of the Media library (`kind=document`, page count read on upload, no preview, folder «Паспорти моделей» when uploaded without a folder); the model keeps only its id in `catalog.Products.PassportMediaFileId`.

- `GET|PUT|DELETE /api/v1/products/{id}/passport` (`getSewingPassport`, `attachSewingPassport`, `removeSewingPassport`): read, attach or replace (`{ mediaFileId }`, a library PDF; PPE refused), remove. A repeat changes nothing.
- `POST /api/v1/products/passports/auto-link` (`autoLinkSewingPassports`, `HeavyOperation`): `{ files: [{ mediaFileId, fileName }], replaceExisting }`, up to 200 files. Every run of 3–6 digits in a name is a site article (`SewingArticle.SaleSku`); a file links when its known articles belong to one sewing model. Per file `status` `linked`, `alreadyLinked` or `notMatched` with `reason`, plus the model found.
- «Товари»: `GET /api/v1/products/overview?withoutPassport=true` filters sewing models without one; the page counts them in `withoutPassport`; each row has `hasPassport`.
- A PDF uploaded again under the same name into the same folder replaces the stored document and keeps its id, so the model link stays and auto-link answers `alreadyLinked`; the upload answers `replaced: true` (CAT-020 R-14). A 429 of the `Upload` limit carries `Retry-After`, readable by the Admin through CORS.
- The library card shows a passport PDF under «Паспорти моделей» and refuses to delete it (`CatalogMediaUsage`).
- `GET /api/media/files/{id}/content` streams a document's bytes for pdf.js (the CDN sends no CORS headers); `contentUrl` in the responses points to it.
- Other modules read a passport through `Catalog.Contracts.Products.IProductPassportReader`.
- Access: page `products` (`access:products`; GET view, PUT edit, DELETE delete, auto-link edit). «Паспорти моделей» is its own menu item and view-only page `model-passports` in the group «Медіатека» (2026-12-09): the document list, a document's card and the content stream take `access:media|model-passports`; uploading, renaming and deleting a PDF stay `media`. Defaults of `model-passports`: Admin, Manager, Seo, WorkshopChief (so a task prints «з паспортом»); a saved role that saw `media` gets it through the Identity data migration `GrantMediaMenuPages`. A passport change is a «Журнал дій» change of the product, part «паспорт».

## Code structure

```text
src/Modules/Catalog/
  Catalog.Domain/Catalog.Domain/Products/Product.Passport.cs          # AttachPassport / RemovePassport on the root
  Catalog.Application/Catalog.Application/Features/Product/
    Commands/AttachSewingPassport/, Commands/RemoveSewingPassport/  # card block
    Commands/AutoLinkSewingPassports/                               # PassportFileName parser, PassportLinkPlan, report
    Queries/GetSewingPassport/                                      # card read, also behind IProductPassportReader
    Shared/Passports/                                               # response, specs (tracked load, SKU owners)
    Queries/GetProductOverviewPage/                                 # withoutPassport filter and chip count
    Queries/GetProductMediaUsages/                                  # passport usages for the library
  Catalog.Api/Catalog.Api/Endpoints/
    Passports/                                                      # PassportsEndpoints + one folder per use case
  Catalog.Contracts/Catalog.Contracts/Products/IProductPassportReader.cs, ProductPassport.cs
  Catalog.Infrastructure/Catalog.Infrastructure/Contracts/Products/ProductPassportReader.cs
  Catalog.Infrastructure/Catalog.Infrastructure/Adapters/Media/CatalogMediaUsage.cs, ProductMediaReader.cs
src/Modules/Media/  # documents: see the library card
```

## Structure diagram

```mermaid
flowchart LR
  Admin[Brevi Admin] --> Endpoints[Catalog Passports endpoints]
  Endpoints --> Handlers[Attach / Remove / Get / AutoLink]
  Handlers --> Product[Product aggregate]
  Handlers --> Db[(catalog.Products.PassportMediaFileId)]
  Handlers --> MediaReader[IProductMediaReader]
  MediaReader -.Media.Contracts.-> Media[Media library documents]
  Media --> Usage[IMediaFileUsageSource] -.implemented by.-> CatalogUsage[CatalogMediaUsage]
  Other[Other modules] -.Catalog.Contracts.-> Reader[IProductPassportReader] --> Handlers
  Admin -- pdf.js --> Content[GET /api/media/files/id/content]
```

## Tests

- `tests/UnitTests/Catalog/Products/Passports/` — `ProductPassportTests` (aggregate, journal), `PassportFileNameTests` (all 124 real Drive names), `SewingPassportHandlerTests` (attach, remove, read, auto-link, usages).
- `tests/UnitTests/Catalog/Products/Overview/ProductOverviewListingTests.cs` — «Без паспорта» filter and count.
- `tests/UnitTests/Media/Documents/` — PDF upload, page count, kind filter, content stream, backfill skip; `MediaDocumentReplaceTests` for the replace by name.
- `tests/HostApiTests/Access/CorsExposedHeadersTests.cs` — `Retry-After` exposed to the Admin.
- `tests/IntegrationTests/Catalog/Products/ProductPassportPersistenceTests.cs` — column, SKU owner query, usages and list flag on PostgreSQL (needs `BREVIERP_CATALOG_TEST_CONNECTION`).

Focused run: `dotnet test tests/UnitTests/UnitTests.csproj --filter "FullyQualifiedName~Passports|FullyQualifiedName~UnitTests.Media.Documents"`.

**Data:** [catalog schema](../../architecture/data-model/catalog.md), [media schema](../../architecture/data-model/media.md)
