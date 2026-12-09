# CAT-020 traceability

| Scenario | Rules | Tasks | Tests | Evidence |
| --- | --- | --- | --- | --- |
| SC-01 PDF upload into «Паспорти моделей» | R-01, R-02, R-04 | TS-01 | `UnitTests.Media.Documents.MediaDocumentTests`, `PdfPigDocumentReaderTests`, `MediaLibraryMigrationTests` (seeded folder) | unit and PostgreSQL, 2026-12-09 |
| SC-02 bulk auto-link | R-09 | TS-05 | `UnitTests.Catalog.Products.Passports.PassportFileNameTests`, `SewingPassportHandlerTests`, `ProductPassportPersistenceTests` (SKU owner query) | unit and PostgreSQL, 2026-12-09 |
| SC-03 card attach, replace, remove | R-05–R-08, R-12 | TS-03, TS-04 | `ProductPassportTests`, `SewingPassportHandlerTests` | unit, 2026-12-09 |
| SC-04 «Без паспорта» chip | R-10 | TS-06 | `ProductOverviewListingTests`, `ProductPassportPersistenceTests` | unit and PostgreSQL, 2026-12-09 |
| SC-05 delete of a used passport | R-11 | TS-04 | `SewingPassportHandlerTests` (usages), existing `MediaLibraryHandlerTests` (refusal) | unit, 2026-12-09 |
| SC-06 pdf.js reads the bytes | R-03 | TS-02, TS-07 | `MediaDocumentTests` | unit, 2026-12-09; not checked against the real CDN |
| SC-07 production print | R-13 | TS-04 | `SewingPassportHandlerTests` (reader) | unit; consumer not built yet |
| SC-08 repeated drop replaces by name | R-14 | TS-08 | `UnitTests.Media.Documents.MediaDocumentReplaceTests`, `HostApiTests.Access.CorsExposedHeadersTests` | unit, 2026-12-09 |
| SC-09 «Медіатека» menu pages and the workshop head's passports | R-15–R-17 | change 2026-12-09 | `MediaMenuAccessTests` (catalogue, defaults, saved roles, `access:a\|b`, migration SQL), `AccessRequirementHandlerTests`, `ApiAccessTests` | unit and host API, 2026-12-09 |
| SC-10 «Файли виробничих завдань» list and viewer | R-18, R-19 | change 2026-12-09 | `ProductionFilesListTests` (list, search by name and number, type, paging, content, validator, contract), `ProductionFilesPersistenceTests` | unit and PostgreSQL, 2026-12-09 |

Endpoints, policies and rate limits: `tests/HostApiTests/Endpoints.snapshot.txt`, `ApiAccessTests`, `RateLimitCoverageTests`. Migrations: applied to a disposable local PostgreSQL 16 by the integration tests (`ProductPassportPersistenceTests`, `MediaLibraryMigrationTests`); not applied to any shared database.
