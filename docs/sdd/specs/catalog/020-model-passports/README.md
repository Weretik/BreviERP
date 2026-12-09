# CAT-020 — Model passports («Паспорти моделей»)

**Status:** backend implemented 2026-12-09 (stage 1); Admin in brevi-web (stage 2); the print from «Виробничі завдання» is a later Production feature (stage 3). **Date:** 2026-12-09. **Module:** Catalog, with Media for the library side.

Every sewing model (a Catalog product of type Sewing, code `MOD-…`) has a passport: one PDF with its drawings, measurements and sewing instructions. The 124 passports now lie on Google Drive under names like «ВЕРДЕ 246-247 — паспорт моделі.pdf»; staff look for them by hand. The owner approved the plan (2026-12-09): the PDFs live in the Media library, the model keeps only a reference to its file (like product photos keep `MediaFileId`), and the workshop later prints the passport of an order's model from the production task with pdf.js in the browser.

## Scope

- In: PDF documents in the Media library (kind, page count, a tab filter, a byte stream for pdf.js); the passport of a sewing model (read, attach or replace, remove); bulk linking by the site article numbers in the file names; a «Без паспорта» filter and chip on «Товари»; the library usage of a passport; a Catalog.Contracts reader for other modules.
- Out: Admin screens (brevi-web: the library tab «Паспорти моделей», the card block, the bulk drop); the print from the production task (Production, a later thread consumes `IProductPassportReader`); PDF previews or text extraction; passports of PPE.

## Decisions

- **D-01:** One passport per sewing model, held as `catalog.Products.PassportMediaFileId` (shared `MediaFileId`, [ADR-0020](../../../architecture/decisions/0020-shared-kernel-ids-across-modules.md)); no foreign key between schemas, as for photos.
- **D-02:** `media.Files` gets `Kind` (Photo, Document) and `PageCount`; a document is any PDF. Existing rows become Photo. The «Фото» search keeps showing photos only unless `kind=document` is asked.
- **D-03:** Page count is read on upload with **PdfPig** 0.1.16 (Apache-2.0, pure .NET, no native code) behind the Media port `IMediaDocumentReader`; an unreadable or encrypted PDF is still stored with `pageCount` null (pdf.js counts pages itself).
- **D-04:** The CDN (adm.tools) is not known to send CORS headers, so pdf.js cannot fetch `publicUrl` from the Admin. `GET /api/media/files/{id}/content` streams a document's bytes from the API (the same download by public URL the preview backfill uses). Photos keep their CDN URLs.
- **D-05:** A PDF uploaded without a folder goes to the library folder «Паспорти моделей», so the bulk drop and the card upload need no folder id. The migration `AddMediaFileKind` creates the folder, so parallel uploads of the first drop never race to make it; the upload still makes it when missing (folder-path logic of `EnsureMediaFolderPath`).
- **D-06:** Routes follow the Catalog convention `api/v1/products/...` (the plan's `/api/catalog/...` adjusted to the code): `GET|PUT|DELETE /api/v1/products/{id}/passport`, `POST /api/v1/products/passports/auto-link`.
- **D-08 (fix 2026-12-09):** The first bulk drop in production hit the `Upload` limit (60 per minute) after about 60 files, and the owner uploaded the rest again: 60 duplicate PDFs were created and auto-link answered `modelHasOtherPassport`. A PDF uploaded again under the same name in the same folder now replaces the stored document (R-14), so a repeated drop is safe and auto-link reports `alreadyLinked`. No unique index yet: the production duplicates must be cleaned first. CORS exposes `Retry-After` so the Admin waits out a 429 instead of failing the file.
- **D-07:** The site article numbers in a name are every run of 3 to 6 digits (ranges written with `-`, `–` or `—`). Numbers that are not a known article are ignored when the others point to one model; a file links only when all known numbers belong to one sewing model.

## Rules

- **R-01:** Upload accepts JPG, PNG, WebP (photo limit `MediaUpload:MaxFileSizeBytes`) and PDF (limit `MediaUpload:MaxDocumentSizeBytes`, 20 MB). The content must match its type (`%PDF-` for PDF). A PDF gets `kind=document`, its page count and no preview.
- **R-02:** `GET /api/media/files?kind=photo|document` (default `photo`) lists one kind. Every file response has `kind`, `pageCount` and `contentUrl` (documents only: `/api/media/files/{id}/content`).
- **R-03:** `GET /api/media/files/{id}/content` returns the bytes of a document (`application/pdf`); a photo or a missing file is 404.
- **R-04:** The nightly `media-thumbnails` backfill skips documents.
- **R-05:** Only a sewing product has a passport; attaching one to PPE is a 409. Changing a model with a passport into PPE is refused like a model with articles.
- **R-06:** `PUT /api/v1/products/{id}/passport` `{ mediaFileId }` attaches or replaces the passport. The file must exist in the library (409 otherwise) and be a document (400 otherwise). Repeating it with the same file changes nothing.
- **R-07:** `DELETE /api/v1/products/{id}/passport` removes the reference (the PDF stays in the library). Removing a missing passport succeeds and changes nothing.
- **R-08:** `GET /api/v1/products/{id}/passport` returns the passport with file name, `publicUrl`, `contentUrl` and `pageCount`; `mediaFileId` null when there is none; `missing` true when the library file is gone.
- **R-09:** `POST /api/v1/products/passports/auto-link` `{ files: [{ mediaFileId, fileName }], replaceExisting }` (1–200 files, no repeated file) answers per file `status` `linked`, `alreadyLinked` or `notMatched` with `reason` `noArticleNumbers`, `articlesNotFound`, `articlesOfDifferentModels`, `modelHasOtherPassport`, `notADocument` or `fileNotFound`, and `productId`, `modelCode`, `modelName` when a model was found. Without `replaceExisting` a model with another passport is not changed. Two files of one request that point to one model: the first wins, the next is `modelHasOtherPassport`.
- **R-10:** `GET /api/v1/products/overview?type=Sewing&withoutPassport=true` shows only models without a passport; the page counts them in `withoutPassport` for the chip; each row has `hasPassport`.
- **R-11:** A PDF used as a passport shows on its library card under «Паспорти моделей» with the model name, and the library refuses to delete it (409 with the model named), like a used photo.
- **R-12:** A passport change goes to «Журнал дій» as a change of the product, part «паспорт».
- **R-13:** `IProductPassportReader.GetAsync(productId)` (Catalog.Contracts) gives other modules the passport's `MediaFileId`, file name, `PublicUrl`, `ContentUrl` and `PageCount`, or null.
- **R-14:** A PDF uploaded into a folder that already holds a document of the same name (normalized as `MediaNames`: trimmed, single spaces; case ignored) replaces that document's content: new bytes under a new storage key, new size and page count, the same `MediaFileId`, name and links; the old CDN object is deleted after the save (a failed delete is only logged). The response is the uploaded file with `replaced: true` (otherwise `false`). Among several rows of one name the one a product uses wins, else the lowest id. Photos are never replaced. «Журнал дій» lists it as a change with «Замінено файл». (fix 2026-12-09, D-08)

## Scenarios

- **SC-01:** Staff drop 124 PDFs into «Паспорти моделей»: each is stored with its page count in the folder «Паспорти моделей»; the «Фото» tab does not show them. (R-01, R-02, D-05)
- **SC-02:** The Admin sends the uploaded files to auto-link: files whose article numbers belong to one model are linked; the others are listed with the reason. Sending the same list again reports them `alreadyLinked` and changes nothing. (R-09)
- **SC-03:** In a model card staff upload a PDF and attach it, replace it with another, or remove it. (R-06, R-07, R-08)
- **SC-04:** «Товари» shows the chip «Без паспорта» with the count, and the filter lists only those models. (R-10)
- **SC-05:** Staff try to delete a passport PDF from the library and are told which model uses it. (R-11)
- **SC-06:** The Admin renders a passport with pdf.js from `contentUrl` (signed-in cookie, same API origin). (R-03)
- **SC-07:** A later production task asks Catalog for the passport of its model and prints it. (R-13)
- **SC-08:** Staff drop the same passports again after a failed run: each PDF whose name already lies in «Паспорти моделей» replaces that document, keeps its id and model link, and auto-link reports it `alreadyLinked`. (R-14, D-08)

## Design

### Media

- `MediaFile.Kind` (`MediaFileKind`: Photo = 1, Document = 2) and `PageCount` (int?, only for a document, positive). `Create` takes them with Photo as default.
- `UploadMediaFile`: `application/pdf` → `.pdf`; signature `%PDF-`; size limit by kind; documents skip `MediaImagePreparer` and get `IMediaDocumentReader.CountPages`; a document without a folder is placed in «Паспорти моделей» (`MediaFolderPaths.EnsureAsync`, shared with `EnsureMediaFolderPath`). A document whose name is already in the target folder (`SameNameDocument`, usage through `IMediaUsageReader`) is replaced through the root method `MediaFile.ReplaceContent` (documents only, `MediaErrors.OnlyDocumentReplaced` otherwise; event `MediaFileAction.Replaced`); the endpoint answers `UploadedMediaFileResponse` (`MediaFileResponse` + `replaced`).
- `SearchMediaFiles` gets `Kind` (default Photo). `MediaFileResponse` gets `Kind` (`photo`/`document`), `PageCount`, computed `ContentUrl`.
- `GetMediaFileContent` query → `IMediaStorage.DownloadAsync(publicUrl)`; endpoint returns `Results.File(bytes, "application/pdf")`.
- `MediaImageBackfill` selects photos only.
- `Media.Contracts.MediaFileInfo` gets `IsDocument`, `PageCount`, `ContentUrl` (optional, so callers stay source-compatible).
- `PdfPigDocumentReader` and `SkiaMediaImageProcessor` share `Infrastructure/Integrations/FileFormats/` (no new one-file folder).

### Catalog

- `Product.PassportMediaFileId`, root methods `AttachPassport(MediaFileId, now)` and `RemovePassport(now)` returning `DomainResult` (`ProductErrors.PassportOnlyForSewing`). `Product.PhotoList.cs` moves into `Products/Photos/` so the aggregate folder keeps six files.
- Use cases in `Features/Product/`: `Commands/AttachSewingPassport`, `Commands/RemoveSewingPassport`, `Commands/AutoLinkSewingPassports` (with the pure `PassportFileName` parser and `PassportLinkPlan`), `Queries/GetSewingPassport`; shared `Shared/Passports` (response, specs). The file check goes through `IProductMediaReader` → `Media.Contracts.IMediaFileReader` (existing dependency, no cycle).
- AutoLink reads: one `IMediaFileReader.GetByIdsAsync` for all files, one projection of the sewing models that own any of the numbers, one tracked load of the models to change, one `SaveChanges`.
- `ProductOverviewSpec` projects `PassportMediaFileId != null`; `ProductOverviewListing` filters; `ProductOverviewPage.WithoutPassport` counts sewing rows without one.
- `GetProductMediaUsages` also matches `PassportMediaFileId`; `CatalogMediaUsage` reports area «Паспорти моделей» for those.
- `Catalog.Contracts.Products.IProductPassportReader` with `ProductPassport`; implemented by `Catalog.Infrastructure/Contracts/Products/ProductPassportReader` through `GetSewingPassportQuery`.
- «Журнал дій»: `Product.PartOf` maps the two methods to «паспорт»; no new event type.

### Planned file map

| Path | Responsibility | State |
| --- | --- | --- |
| `Media.Domain/Files/MediaFile.cs`, `MediaFileKind.cs` | kind and page count | changed, new |
| `Media.Application/Abstractions/IMediaDocumentReader.cs`, `MediaUploadSettings.cs` | page count port, document size limit | new, changed |
| `Media.Application/Features/Files/Commands/UploadMediaFile/*` | PDF type, signature, size, page count, passport folder | changed |
| `Media.Application/Features/Files/Queries/GetMediaFileContent/*` | bytes of a document | new |
| `Media.Application/Features/Files/Queries/SearchMediaFiles/*` | kind filter | changed |
| `Media.Application/Features/Folders/Shared/MediaFolderPaths.cs` | find or create a folder path | new (from `EnsureMediaFolderPathHandler`) |
| `Media.Infrastructure/Integrations/FileFormats/PdfPigDocumentReader.cs` | PdfPig page count | new (Skia moves here) |
| `Media.Infrastructure/Persistence/Migrations/*_AddMediaFileKind.cs` | `Kind` default 1, `PageCount` null, index | new |
| `Media.Api/Endpoints/Files/GetMediaFileContent/`, `SearchMediaFiles/` | content stream, `kind` parameter | new, changed |
| `Catalog.Domain/Products/Product.Passport.cs`, `Photos/Product.PhotoList.cs` | passport root methods; photo list moved | new, moved |
| `Catalog.Application/Features/Product/Commands/{AttachSewingPassport,RemoveSewingPassport,AutoLinkSewingPassports}/` | use cases | new |
| `Catalog.Application/Features/Product/Queries/GetSewingPassport/`, `Shared/Passports/` | read, response, specs | new |
| `Catalog.Application/Features/Product/Queries/GetProductOverviewPage/*` | filter, chip count, `hasPassport` | changed |
| `Catalog.Application/Features/Product/Queries/GetProductMediaUsages/*` | passport usages | changed |
| `Catalog.Contracts/Products/IProductPassportReader.cs`, `ProductPassport.cs` | reader for other modules | new |
| `Catalog.Infrastructure/Contracts/Products/ProductPassportReader.cs`, `Adapters/Media/*` | contract implementation, usage area, media fields | new, changed |
| `Catalog.Infrastructure/Persistence/Migrations/*_AddProductPassport.cs` | nullable column and index | new |
| `Catalog.Api/Endpoints/Passports/` | four endpoints | new |

### Data and migrations

- Media `AddMediaFileKind`: `Files.Kind integer NOT NULL DEFAULT 1`, `Files.PageCount integer NULL`, index `(Kind, Id)` for the tab list (newest first), and the root folder «Паспорти моделей» when it does not exist. Expand only: the previous release ignores both columns and its inserts get Photo.
- Catalog `AddProductPassport`: `Products.PassportMediaFileId integer NULL`, filtered index where not null (usage lookup and the auto-link check). Expand only.
- Rollback: the previous release runs on the new schema; dropping the columns is a later contract step, not needed.

### Idempotency, concurrency, transactions ([rules](../../../standards/idempotency-rules.md))

- Attach and remove set target values: a repeat changes nothing and raises no journal entry. Two staff editing one model: the last write wins (one column, no derived data), as for the overview fields.
- Auto-link is idempotent by state (`alreadyLinked`), one `SaveChanges`, no outside side effect, so no `requestId`.
- A photo upload creates a file each time (no key). A PDF upload is idempotent by name within its folder (R-14): a repeat replaces the content and keeps the id. Two parallel uploads of one new name can still both create a row (no unique index while production holds duplicates); accepted, because the Admin uploads one file at a time.

### Access («Права доступу»)

- No new page key. Catalog endpoints use `access:products` (GET view, PUT edit, DELETE delete; auto-link is a POST that edits, marked `RequireAccessAction(Edit)`); defaults Admin and Manager, Accountant view. The library tab and the content stream are part of `media` (Admin, Manager; Seo view and upload). A role made on «Права доступу» gets what it is given there; no rule inside depends on the role.
- Closed 2026-12-09 (owner): «Паспорти моделей» became its own view-only page `model-passports`, and «Начальник цеху» gets it by default; see «Change 2026-12-09».

### Rate limits ([rules](../../../standards/rate-limit-rules.md))

| Endpoint | Decision |
| --- | --- |
| `GET/PUT/DELETE /api/v1/products/{id}/passport` | global: signed-in, cheap |
| `POST /api/v1/products/passports/auto-link` | `HeavyOperation`: bulk link of up to 200 files |
| `GET /api/media/files/{id}/content` | `Upload`: a file transfer of up to 20 MB through the API |
| `POST /api/media/files` (PDF) | `Upload` (unchanged, 60 per minute); a 429 carries `Retry-After`, exposed through CORS so the Admin waits and retries the file |

### Non-functional

Volume: 124 passports today, about 1–3 MB each, one per model; auto-link once per bulk drop. Reads follow the system targets in [quality targets](../../../architecture/overview/quality-targets.md). The content stream holds the whole file in memory (≤ 20 MB) on a 512 MiB instance; acceptable for a few staff at once. No new paid service; CDN storage grows by about 300 MB.

## Risks

- A name with a typo in the numbers links nothing or the wrong model; auto-link reports the model name next to each file so staff can check, and the card can replace it.
- Folder file counts in «Фото» include documents in «Паспорти моделей».
- PdfPig may fail on an exotic PDF; the file is kept with `pageCount` null.

## Tasks

- **TS-01** Media: kind, page count, PDF upload, kind filter, backfill skip, migration. Tests: `MediaDocumentTests`, `PdfPigDocumentReaderTests`.
- **TS-02** Media: content stream and contract fields. Tests: `MediaDocumentTests`.
- **TS-03** Catalog domain: passport root methods, type change guard, journal part. Tests: `ProductPassportTests`.
- **TS-04** Catalog: attach, remove, get, usages, contract reader, migration. Tests: `SewingPassportHandlerTests`.
- **TS-05** Catalog: file-name parser and auto-link. Tests: `PassportFileNameTests` (all 124 real names), `SewingPassportHandlerTests`.
- **TS-06** Catalog: «Без паспорта» filter and chip. Tests: `ProductOverviewListingTests`.
- **TS-07** Endpoints, OpenAPI, endpoint snapshot, docs and maps.
- **TS-08** (fix) Replace a PDF uploaded again under the same name; expose `Retry-After`. Tests: `MediaDocumentReplaceTests`, `CorsExposedHeadersTests`.

See [traceability](traceability.md) and the [final audit](audit.md).

## Contract handoff (brevi-web)

- `GET /api/media/files?kind=document` for the tab «Паспорти моделей»; `MediaFileResponse` has `kind` (`photo`/`document`), `pageCount`, `contentUrl`.
- `POST /api/media/files` accepts `application/pdf` (≤ 20 MB); without `folderId` the PDF lands in «Паспорти моделей». It answers `UploadedMediaFileResponse` with `replaced` (R-14); a 429 has a readable `Retry-After` (seconds).
- `GET /api/media/files/{id}/content` (`getMediaFileContent`): PDF bytes for pdf.js, same cookie session.
- `GET|PUT|DELETE /api/v1/products/{id}/passport` → `SewingPassportResponse { productId, mediaFileId, fileName, publicUrl, contentUrl, pageCount, missing }`; PUT body `{ mediaFileId }`.
- `POST /api/v1/products/passports/auto-link` body `{ files: [{ mediaFileId, fileName }], replaceExisting }` → `PassportLinkReport { files: [{ mediaFileId, fileName, status, reason, productId, modelCode, modelName }], linked, alreadyLinked, notMatched }`.
- `GET /api/v1/products/overview?withoutPassport=true`; page `withoutPassport`; row `hasPassport`.

## Change 2026-12-09: «Медіатека» menu items

The owner asked for the sidebar group «Фото» to become «Медіатека» (it now holds photos and files) with three menu items instead of tabs, a new list of production task files, and passports for «Начальник цеху» so a task prints «з паспортом». Lightweight change of this feature; no new SDD.

- **R-15** The menu group is «Медіатека» with «Бібліотека фото» (`/media`), «Паспорти моделей» (`/media/passports`; the old `/media?tab=passports` redirects) and «Файли виробничих завдань» (`/media/production-files`). `AccessCatalog` moves `media` to the group «Медіатека».
- **R-16** «Паспорти моделей» is page `model-passports`, view only: see and open passport PDFs. Uploading, renaming and deleting a PDF stays `media` (create, edit, delete), linking it to a model stays `products` edit, so nothing a role could do changes. Document reads of Media (`kind=document` list, a document's card, `getMediaFileContent`) take `access:media|model-passports`; a photo (`kind=photo`, the card of a photo) asks `access:media` in the endpoint. Folders and every write stay `access:media`. A separate key because the director grants the workshop head passports without the photo library.
- **R-17** Defaults: `model-passports` view for Admin, Manager, Seo (they saw the tab through `media`) and WorkshopChief (owner, 2026-12-09); `production-files` view for Admin, Manager and WorkshopChief (who see production tasks). Both have `DefaultsForSavedRoles`, so a saved built-in role gets them; the Identity data migration `GrantMediaMenuPages` gives `model-passports` view to every saved role with `media` view and `production-files` view to every saved role with `production-orders` view, unless the role already has the key. The previous release drops the unknown keys when it reads rights.
- **R-18** «Файли виробничих завдань» lists files of every production task (`production.OrderFiles`, owned by Production: Production stores them straight on the CDN through `ICdnStorage`, they are not Media rows), the last added first, 50 a page (≤ 100): name, kind of the task block (Sizes, Application, Extra, Photo), content type, size, who added it and when, the task number and id, the item's position and model name. Search words match the file name (generated `SearchText`, trigram index); a word like «Ц-00012», «ц12» or «12» also matches the task number. `type=image` keeps pictures (`image/*`), `type=document` the rest. Deleted files and files of deleted tasks are left out. Read-only: files are added and deleted in the task.
- **R-19** `GET /api/production/files/{id}/content` returns the bytes of a task's PDF or JPEG/PNG/WebP/GIF picture for the viewer (the CDN sends no CORS headers); any other type, a deleted file and an old Google Drive link are 404 and open by their link, so no HTML or SVG is ever served from the API origin. Policy `access:production-files|production-orders`, so the task page can use it too. `ICdnStorage` gains `DownloadAsync` (Media implements it over its CDN adapter).
- **Policy with several pages.** `AccessPolicies.ForAny` builds `access:a|b`: any one page lets the request through, and a page that lacks the request's action refuses instead of falling back to edit or view, so the view-only `model-passports` never lets a write through.

| Endpoint | Rate limit decision |
| --- | --- |
| `GET /api/production/files` (`getProductionFiles`) | global: signed-in, cheap paged read |
| `GET /api/production/files/{id}/content` (`getProductionFileContent`) | `Upload`: a file transfer of up to 20 MB through the API |

Data: `production.OrderFiles.SearchText` (generated, stored) with a GIN `gin_trgm_ops` index, migration `IndexOrderFileSearch` (additive). Idempotency: reads only.

Contract handoff: `getProductionFiles` (`search`, `type`, `page`, `pageSize`) → `ProductionFilesPageResponse { page, pageSize, total, items: ProductionFileRowResponse[] }` with `isImage`, `isViewable`, `isOldLink`; `getProductionFileContent` bytes like `getMediaFileContent`; `/api/auth/session/access` lists the new keys.

Evidence: `UnitTests.Identity.MediaMenuAccessTests`, `UnitTests.Production.Orders.ProductionFilesListTests`, `HostApiTests` (`ApiAccessTests`, `AccessRequirementHandlerTests`, endpoint snapshot, OpenAPI rules), `ArchitectureTests`; integration on a local PostgreSQL 16 in [traceability](traceability.md).

## Evidence (2026-12-09)

- Unit: `dotnet test tests/UnitTests/UnitTests.csproj --filter "FullyQualifiedName~UnitTests.Media|FullyQualifiedName~UnitTests.Catalog.Products"` passed.
- Architecture: `dotnet test tests/ArchitectureTests/ArchitectureTests.csproj` passed. Host API: `dotnet test tests/HostApiTests/HostApiTests.csproj` passed (endpoint snapshot updated).
- Integration on a local PostgreSQL 16: `ProductPassportPersistenceTests`, `ProductPhotoPersistenceTests`, `IntegrationTests.Catalog.Products`, `IntegrationTests.Media` passed.
- Fix TS-08 (2026-12-09): `--filter FullyQualifiedName~UnitTests.Media` passed, architecture and Host API tests passed.
- Not checked: the real CDN download through `getMediaFileContent`, and the migrations on the production database.
