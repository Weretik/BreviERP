# Media schema

Code model reviewed 2026-11-03. `Media.Infrastructure.Persistence.MediaDbContext` owns schema `media`; migration history is `media.__EFMigrationsHistory`. Migration `InitialMedia` creates the tables and copies uploaded photos from `catalog."MediaFiles"` ([MED-001](../../specs/media/001-media-library/README.md)); `MediaThumbnails` adds the preview columns.

| Table | Identity / relationships / purpose |
| --- | --- |
| Folders | Generated int id. Name (120), nullable ParentId FK → Folders (restrict), CreatedAt, UpdatedAt. Index ParentId. Sibling names are unique ignoring case (checked by the handlers) |
| Files | Generated int id, the same ids as the old `catalog.MediaFiles`. FileName (255), Alt (300), nullable FolderId FK → Folders (restrict), ContentType, SizeInBytes, StorageProvider, unique StorageKey, PublicUrl, Width, Height, ThumbnailStorageKey (500), ThumbnailUrl (1000), ImageProcessedAt (null until size and preview are made; documents never get one), Kind (1 photo, 2 PDF document; default 1), PageCount (documents only, null when unreadable) ([CAT-020](../../specs/catalog/020-model-passports/README.md), migration `AddMediaFileKind`, which also adds the root folder «Паспорти моделей»), SourceKey (500, unique when set: where an imported photo came from, e.g. `old-site:catalog/a.jpg`, CAT-018), CreatedAt, UpdatedAt. Indexes FolderId, (Kind, Id) for the per-kind lists, and a filtered index on `ImageProcessedAt IS NULL` for the nightly backfill |
| OutboxMessages | UUID id. Messages to other modules saved with the change ([outbox](../../operations/jobs/outbox.md)): today `activity.recorded` for «Журнал дій». Filtered index on CreatedAt where ProcessedAt IS NULL |

`catalog.ProductPhotos.MediaFileId` and `catalog.Products.PassportMediaFileId` store a `media.Files.Id` as a value; there is no foreign key between the schemas.
