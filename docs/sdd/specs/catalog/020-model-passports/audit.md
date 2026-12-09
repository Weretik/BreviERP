# CAT-020 final audit (2026-12-09)

Scope: the whole feature on branch `feat/model-passports-media` (Media documents, Catalog passports, endpoints, contracts, migrations, tests, docs), checked against the [module rules](../../../standards/module-rules.md), [database rules](../../../standards/database-rules.md), [idempotency rules](../../../standards/idempotency-rules.md), [rate limit rules](../../../standards/rate-limit-rules.md) and the [«Права доступу» checklist](../../../architecture/security/authorization/roles-and-policies.md#new-feature-or-page-права-доступу-checklist).

**Quality targets (step 0):** [quality-targets.md](../../../architecture/overview/quality-targets.md) holds the system targets (reads P95 1 s / P99 3 s, writes P95 2 s / P99 5 s, long operations 10 s). The feature is not on a hot path: about 124 passports, a bulk link once per drop, single-row card reads; no own target beyond the system default. Not measured in production yet.

## Checked and passing

- Module boundaries: Catalog reads the library only through `Media.Contracts.IMediaFileReader` (existing dependency, no cycle); Media learns usages through the `IMediaFileUsageSource` port; other modules get passports through `Catalog.Contracts.IProductPassportReader`. No new project references.
- DDD: `Product` stays the root; `PassportMediaFileId` (shared typed `MediaFileId`) has a private setter and changes only through `AttachPassport` / `RemovePassport` returning `DomainResult`; the PPE rule and the type-change guard live in the aggregate. `MediaFile.Kind` and `PageCount` are guarded in the factory.
- CQRS: reads use `AsNoTracking` projections (`ProductPassportRowSpec`, `SewingModelsBySkuSpec`, `ProductOverviewSpec`); commands load the aggregate tracked and save once.
- Handlers: load → outside check (library file, kind) → aggregate method → one `SaveChanges` → DTO. Auto-link: one library read, one SKU query, one tracked load, one `SaveChanges`; no query in a loop.
- Validators: every new command and query, Ukrainian messages; the overview flag needs none.
- Errors: typed `ProductErrors.PassportOnlyForSewing` (409) and `Result.Invalid/Conflict/NotFound` through the one mapper.
- Folders: `FolderSizeTests` and `ApiLayoutTests` pass; `Product.PhotoList.cs` moved into `Products/Photos/` to keep the aggregate folder at six files; Skia and PdfPig share `Integrations/FileFormats/` (no one-file folder).
- Migrations: expand only (new nullable or defaulted columns, indexes, one seed row); the previous release keeps working.
- Endpoints: `WithName`, `WithSummary`, `Produces`, `ProducesProblem`; `access:products` / `access:media`; rate limits recorded in the SDD and the table; endpoint snapshot updated.
- Package: PdfPig 0.1.16 (Apache-2.0) was already a central package used by Catalog.

## Findings

| ID | Severity | Status | Path | Finding | Resolution / evidence |
| --- | --- | --- | --- | --- | --- |
| AF-01 | Medium | Fixed | `Media.Application/.../Folders/Shared/MediaFolderPaths.cs` | The bulk drop uploads PDFs in parallel; folder names are unique only by a handler check, so the first drop could create «Паспорти моделей» twice. | Migration `AddMediaFileKind` seeds the folder; `MediaLibraryMigrationTests.New_database_without_catalog_gets_only_the_passport_folder`. |
| AF-02 | Low | Fixed | `Media.Application/.../Activity/EventHandlers/MediaFileActivity.cs` | «Журнал дій» named an uploaded PDF «Фото». | Type title «Документ» for documents; `MediaDocumentTests.Uploaded_document_reads_as_a_document_in_the_journal`. |
| AF-03 | Low | Fixed | `tests/HostApiTests/Http/OpenApiDocumentRulesTests.cs` | `getMediaFileContent` returns bytes, so the «every read declares its body» rule failed. | Listed with the other file reads (`getCrmQuotePdf`); host tests pass. |
| AF-04 | Low | Accepted | `UploadMediaFileHandler` | If the folder were missing, the first PDF commits the folder and then the file (two commits); a stop in between leaves an empty folder. | Harmless and now only after someone deletes the seeded folder. |
| AF-05 | Medium | Open (stage 3) | `GetMediaFileContentEndpoint` | `contentUrl` needs `access:media` view; «Начальник цеху» has no default `media` right, so the production print cannot use it as is. | Decide in the Production thread: grant `media` view, or stream through a Production endpoint over a Media contract. |
| AF-06 | Low | Accepted | `GetMediaFileContentHandler` | The stream holds the whole file (≤ 20 MB) in memory on a 512 MiB instance. | Few staff at once; `Upload` rate limit. Revisit with a streaming download if passports grow. |
| AF-07 | Low | Accepted | `GetMediaFoldersHandler` | Folder counts include documents. | The passport folder holds only documents; noted in the SDD risks. |
