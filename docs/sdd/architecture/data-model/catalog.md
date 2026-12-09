# `catalog` — Catalog Module Data

**Source:** [Catalog snapshot](../../../../src/Modules/Catalog/Catalog.Infrastructure/Catalog.Infrastructure/Persistence/Migrations/CatalogDbContextModelSnapshot.cs) and [configurations](../../../../src/Modules/Catalog/Catalog.Infrastructure/Catalog.Infrastructure/Persistence/), reviewed on 2026-10-21. [Back to the database map](README.md). Related features: [products](../../features/catalog/products.md), [categories](../../features/catalog/categories.md), [photo library](../../features/media/library.md).

| Table | PK | Main data and purpose |
| --- | --- | --- |
| `Products` | `Id` | Product: `Name`, `RuName`, `Slug`, `Type`, description, and dates. `PassportMediaFileId` (nullable, filtered index where set) is the `media.Files.Id` of a sewing model's PDF passport, stored as a value without a foreign key ([CAT-020](../../specs/catalog/020-model-passports/README.md), migration `AddProductPassport`). |
| `ProductCatalogProfiles` | `ProductId` | Product-owned «Товари» page fields: section ID from `reference.ProductSections` (no FK), season, activity, link to the current public site, short description for a quote; plus nullable PPE supplier offer, unit, sale SKU (PPE site article). Separate from legacy pricing percentages. |
| `SewingPricingSettingsVersions` | generated long `Id` | Immutable thirteen-input settings revision, effective instant, formula version, approval and source JSON/SHA-256. Unique revision and source hash. |
| `SewingCalculations` | generated long `Id`; unique UUID `PublicId` / `RequestId` | Immutable full calculation JSON, actor/time and restrictive composite Product/Article ownership. Blocked results retain diagnostic evidence. |
| `SewingPricePublications` | generated long `Id`; unique UUID `PublicId` | Unique calculation FK, actor/time; exact prices come from retained calculation JSON. Append-only history; highest publication ID is current per Article. |
| `ProductCategories` | `Id` | Category: `ParentId` (FK), `Path`, `Level`, names, and `Slug`. |
| `ProductCategoryLinks` | `ProductId`, `Id` | Product-to-category link; `Id` is an FK to the category. |
| `ProductPhotos` | `ProductId`, `Id` | Product photo: `MediaFileId`, order, and visibility flags. |
| `MediaFiles` | `Id` | Legacy copy kept after the move to the [Media schema](media.md); not mapped by `CatalogDbContext`. |
| `ProductInformationBlocks` | `Id` | Product text blocks; `ProductId` (FK). |
| `ProductCharacteristicTables` | `Id` | Product characteristic tables; `ProductId` (FK). |
| `ProductCharacteristicRows` | `Id` | Characteristic rows; `TableId` (FK). |
| `SewingProductDetails` | `ProductId` | Sewing product details; the PK is also an FK to the product. |
| `PpeProductDetails` | `ProductId` | PPE details: `SupplierId`, `BasePrice`; the PK is also an FK to the product. |
| `SewingProductFabrics` | `ProductId`, `FabricId` | Fabrics for a sewing product, primary flag, and order. |
| `SewingProductAccessories` | `ProductId`, `GarmentAccessoryId` | Sewing product accessories and quantities. |
| `SewingProductOperations` | `ProductId`, `GarmentPartOperationId` | Operations for a sewing product. |
| `SewingArticles` | generated long `Id` | Product-owned immutable globally unique sale SKU, activity and order; alternate key `(ProductId, Id)`. |
| `SewingMaterialLines` | generated long `Id` | Shared fabric/accessory/non-inventory cost inputs or a variant's one fabric (CAT-015), quantity/unit and an optional comment. Composite Article FK prevents cross-parent links. |
| `SewingOperationLines` | generated long `Id` | Shared operation reference, quantity, optional manual minutes and an optional comment. |
| `OutboxMessages` | UUID `Id` | Messages to other modules saved with the change ([outbox](../../operations/jobs/outbox.md)): today `activity.recorded` for «Журнал дій». Filtered index on `CreatedAt` where `ProcessedAt IS NULL`. |

Migration `20261024215605_AddSewingComposition` adds nullable unique `Products.ModelCode` and the `Products.CompositionVersion` concurrency token. Migration `20261025093328_AddCatalogImportProfiles` adds profiles, permits metre-based accessories, and replaces the unique operation-reference index with a nonunique index so individual occurrences retain their manual times. Both were applied locally; see [catalogue import](../../features/catalog/catalog-import.md). The job's separate `imports` schema contains batch/source provenance and source-to-target IDs in the same PostgreSQL database.

```mermaid
erDiagram
    ProductCategories ||--o{ ProductCategories : "ParentId FK"
    Products ||--o{ ProductCategoryLinks : "ProductId FK"
    ProductCategories ||--o{ ProductCategoryLinks : "Id FK"
    Products ||--o{ ProductPhotos : "ProductId FK"
    Products ||--o{ ProductInformationBlocks : "ProductId FK"
    Products ||--o{ ProductCharacteristicTables : "ProductId FK"
    ProductCharacteristicTables ||--o{ ProductCharacteristicRows : "TableId FK"
    Products ||--o| SewingProductDetails : "ProductId FK"
    Products ||--o| PpeProductDetails : "ProductId FK"
    SewingProductDetails ||--o{ SewingProductFabrics : "ProductId FK"
    SewingProductDetails ||--o{ SewingProductAccessories : "ProductId FK"
    SewingProductDetails ||--o{ SewingProductOperations : "ProductId FK"
    Products ||--o{ SewingCalculations : "ProductId FK"
    SewingArticles ||--o{ SewingCalculations : "ProductId + ArticleId FK"
    SewingCalculations ||--o| SewingPricePublications : "CalculationId FK"
```

`ProductPhotos.MediaFileId` stores a `media.Files.Id` as a value, without a foreign key. `PpeProductDetails.SupplierId`, along with `FabricId`, `GarmentAccessoryId`, and `GarmentPartOperationId` in sewing links, reference [Reference](reference.md) lookup data by ID without cross-module FKs.

The [publication stage](../../specs/catalog/003-sheet-pricing-parity/publication-implementation.md) adds immutable calculation/publication records through `AddSewingPriceHistory` and `EnforceSewingCalculationArticleOwnership`. History records cannot be orphaned by Product/Article deletion. Published price consumers still await TS-005; adding these tables does not switch legacy Product price projections.

## PPE pricing versions

`PpePricingRuleVersions` stores long internal IDs, unique public/request UUIDs, exact indexed rule code, typed values in jsonb and approval/source metadata. `PpePricingOfferVersions` stores the same lifecycle per Product, with a restrictive Product FK and `(ProductId, Id)` index. Latest-version selection is deterministic; request hashes bind retries to actor and input. Imported drafts have no approval actor/time. The API appends an approved revision instead of overwriting the baseline. Approved versions become effective immediately; source dates remain provenance and never schedule future activation. See [PPE pricing](../../features/catalog/ppe-pricing.md).

## PPE supplier price import

`PpePriceSources` holds the saved settings of an «Імпорт цін» source: string key PK (the source list lives in code), optional Reference supplier ID (no cross-module FK), discount `numeric(5,2)`, update time and actor. A source without a row uses its defaults. `PpePriceImportRuns` records each applied import (identity ID, source key, trigger, actor, finish time, counts, problems in jsonb) with a `(SourceKey, Id)` index for the latest run. See [PPE supplier price import](../../features/catalog/ppe-supplier-prices.md).
