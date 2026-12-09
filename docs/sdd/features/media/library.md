# Media library («Медіатека → Бібліотека фото»)

**Menu (CAT-020, 2026-12-09):** the menu group «Медіатека» holds «Бібліотека фото» (page `media`), «Паспорти моделей» (page `model-passports`, view only: the PDF documents below) and «Файли виробничих завдань» (page `production-files`, a Production read, see [production orders](../production/production-orders.md)). Access: folders, photo reads and every write (passport PDFs too) are `access:media`; `searchMediaFiles`, `getMediaFile` and `getMediaFileContent` are `access:media|model-passports`, and `kind=photo` or the card of a photo also asks `access:media` in the endpoint (`MediaAccess.SeesPhotosAsync`), so the workshop head (`model-passports` by default) opens passports without the photo library. `ICdnStorage.DownloadAsync` reads a raw CDN file back for other modules.

Folders and subfolders of photos on the Brevi CDN: upload, search by name or folder, rename, move and delete. Every photo gets its size and a WebP preview (480 px) on upload; the `brevierp-sync` step `media-thumbnails` (Mon–Fri 09:00) fills them for older photos. Products keep the photo id and read the URL through the host. PDF documents ([CAT-020](../../specs/catalog/020-model-passports/README.md)): `kind=document` with its page count (PdfPig), no preview, the folder «Паспорти моделей» when uploaded without a folder; a PDF uploaded again under a name already in its folder (normalized, case ignored) replaces that document's content and keeps its id and links (`MediaFile.ReplaceContent`, response `replaced: true`, journal «Замінено файл»; photos always make a new file); `GET /api/media/files?kind=document` lists them (default `photo`), and `GET /api/media/files/{id}/content` streams one for pdf.js because the CDN sends no CORS headers. Sewing models keep a document as their passport ([card](../catalog/model-passports.md)). [SDD](../../specs/media/001-media-library/README.md), [contract](../../contracts/openapi.json), [tables](../../architecture/data-model/media.md).

## Code structure

```text
src/Modules/Media/
  Media.Domain/Media.Domain/
    Folders/           # MediaFolder, MediaFolderTree (depth, branch, move checks)
    Files/MediaFile.cs # photo or document row created after the CDN upload; SetImage stores size and preview
    Files/MediaFileKind.cs # Photo, Document
    MediaNames.cs      # name normalization shared by folders and photos
  Media.Application/Media.Application/
    Abstractions/      # IMediaDbContext, IMediaStorage (CDN), IMediaImageProcessor, IMediaDocumentReader, IMediaUsageReader, MediaUploadSettings
    Features/Folders/  # Queries/GetMediaFolders; Commands/CreateMediaFolder, UpdateMediaFolder (rename/move), DeleteMediaFolder, EnsureMediaFolderPath; Shared/ messages, validator, MediaFolderResponse, MediaFolderPaths (find or create a path)
    Features/Files/    # Queries/SearchMediaFiles (kind), GetMediaFile (+usages), GetMediaFileContent (PDF bytes), GetMediaFilesByIds, GetMediaFilesBySourceKeys; Commands/UploadMediaFile (signature check, PDF page count, SameNameDocument replace, UploadedMediaFileResponse), UpdateMediaFile, MoveMediaFiles, DeleteMediaFile
    Features/Files/Shared/Images/ # MediaImagePreparer (size + preview upload, shared by upload and backfill), MediaImageBackfill (brevierp-sync previews)
  Media.Infrastructure/Media.Infrastructure/
    Persistence/       # MediaDbContext (schema media), configurations, migrations
    Integrations/AdmTools/ # AdmToolsMediaStorage (CDN adapter, download by public URL), options
    Integrations/FileFormats/ # SkiaMediaImageProcessor (SkiaSharp: size, EXIF turn, WebP preview), PdfPigDocumentReader (page count)
    DependencyInjection/
  Media.Api/Media.Api/
    Endpoints/Folders/  # /api/media/folders, one <UseCase>/ folder each
    Endpoints/Files/    # /api/media/files; UploadMediaFileEndpoint binds multipart file + folderId
  Media.Contracts/Media.Contracts/{Files,Imports,Storage}/   # IMediaFileReader, IMediaFileUploader, IMediaUrlImporter, ICdnStorage; port IMediaFileUsageSource (ADR-0019)
  Media.Infrastructure/Media.Infrastructure/Contracts/       # their implementations
src/Modules/Catalog/Catalog.Infrastructure/Catalog.Infrastructure/Adapters/Media/ProductMediaReader.cs  # Catalog IProductMediaReader → Media.Contracts
src/Modules/Media/Media.Infrastructure/Media.Infrastructure/Contracts/Files/MediaUsageReader.cs  # Media IMediaUsageReader → every IMediaFileUsageSource
src/Modules/Catalog/Catalog.Infrastructure/Catalog.Infrastructure/Adapters/Media/CatalogMediaUsage.cs  # products that use a photo or a PDF passport
src/Modules/Crm/Crm.Infrastructure/Crm.Infrastructure/Adapters/Media/EmbroideryMediaUsage.cs  # embroidery «Макет» that use a photo
src/Bootstrapper/Host.Seed/Jobs/Tasks/Maintenance/MediaThumbnailsTaskRunner.cs # task media-thumbnails
```

## Structure diagram

```mermaid
flowchart LR
  Admin[Brevi Admin] --> Endpoints[Media endpoints]
  Endpoints --> UseCases[Mediator use cases]
  UseCases --> Db[(media schema)]
  UseCases --> Cdn[AdmToolsMediaStorage → CDN]
  UseCases --> Usage[IMediaUsageReader]
  Usage --> Source[IMediaFileUsageSource port] -.implemented by.-> Users[Catalog products, Crm embroidery]
  CatalogHandlers[Catalog product handlers] --> Reader[IProductMediaReader]
  Reader -.Media.Contracts.-> MediaQuery[Media GetMediaFilesByIdsQuery]
```

## Tests

- `tests/UnitTests/Media/` — folder tree and handler scenarios on SQLite in memory with a fake CDN; `MediaImageTests` for size, previews, EXIF turn and backfill; `Documents/` for PDF upload, page count, kind filter, content stream, the backfill skip and the replace by name (`MediaDocumentReplaceTests`).
- `tests/ArchitectureTests/Modules/Site/MediaDependencyTests.cs` — layer references, own schema and history.
- `tests/IntegrationTests/Media/MediaLibraryMigrationTests.cs` — copy of old Catalog photos and the seeded folder «Паспорти моделей» (needs `BREVIERP_CATALOG_TEST_CONNECTION`).

Focused run: `dotnet test tests/UnitTests/UnitTests.csproj --filter FullyQualifiedName~UnitTests.Media`.

**Data:** [media schema](../../architecture/data-model/media.md)
