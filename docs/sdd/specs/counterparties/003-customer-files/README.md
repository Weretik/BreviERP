# CP-003 — Files of a client card («Файли»)

**Status:** backend implemented 2026-12-19 (plan approved by the owner the same day); Admin tab in brevi-web. **Module:** Counterparties, schema `counterparties`. **Asked by:** the client (Юлія, letter of 2026-12-19, item 4; sheet «Бреви CRM — правки и приёмка», row 4) through the owner.

A manager keeps the client's documents (contracts, requisites, layouts, photos, price lists) in KeepinCRM next to the client. Brevi has no place for them. The client card gets a tab «Файли»: several files of any type, each with its name, size, the date and who uploaded it; open or download, delete.

Decided with the owner 2026-12-19: part of the Counterparties module (no new module), files stored where the files of production tasks are (the Brevi CDN through `Media.Contracts.Storage.ICdnStorage`); every manager sees and changes the files of every client, not only of owned clients.

## Rules

- **R-01 (upload):** One request uploads one file; the Admin sends several files one after another. Any type. At most 100 MB per file (the same limit as a production task file, `ProductionOrderFile.MaxBytes`); an empty file is refused. The name is the browser's file name without a folder path, up to 255 characters. At most 500 files per client (not deleted ones).
- **R-02 (storage):** The file goes to the CDN under `/counterparties/customers/<customer publicId>/<random id><safe extension>`; the random id makes the address impossible to guess. If saving the row fails, the uploaded object is deleted (best effort), as in production files.
- **R-03 (who and when):** Each file keeps who uploaded it (staff `UserId`; the name comes from Identity at read time, as in the history) and when (`UploadedAt`, UTC).
- **R-04 (delete):** Delete hides the file from the card at once (soft delete: `DeletedAt`, `DeletedBy`) and then removes the object from the CDN; a CDN leftover is only logged. A deleted file cannot be opened.
- **R-05 (history):** Upload and delete each write one «Історія змін» line in the same transaction (actions `FileAdded` and `FileRemoved`, the file name as the subject) and a «Журнал дій» entry («Додано файл: …», «Видалено файл: …»). A file does not raise the card's revision, so an open edit form does not become stale.
- **R-06 (merge):** When two clients are merged, the files of the merged client move to the one that stays.
- **R-07 (access):** «Права доступу» key `counterparties` (no new page). Reading the list and opening a file need view; upload and delete need the `Edit` action. Unlike the card's other tabs there is no owner scope: every staff member with the right works with the files of every client (owner's decision 2026-12-19). A merged client, a file of another client or a deleted file is 404.
- **R-08 (reading, CQRS):** The list is a projection of the not deleted files, newest first, without loading the `Customer` aggregate; the uploader's name comes from Identity at read time (`IActivityActorNames`). The Admin counts the list for the tab label.
- **R-09 (opening):** `GET …/files/{fileId}/content` sends the bytes through the API, so the access check applies: a PDF or picture inline, anything else (or `?download=true`) as an attachment with the original name. A file over 20 MB is a redirect to its CDN address instead, so the API never holds 100 MB in memory.
- **R-10 (rate limit and idempotency):** upload and content name the `Upload` policy; the list and delete are cheap signed-in calls under the global soft limit. Uploads take no `requestId`: under the [idempotency rules](../../../standards/idempotency-rules.md) a file upload is an admin create without a natural key, the button is locked while the request runs, and a double file can be deleted. Delete of a deleted file is 404, never 500.

## Scenarios

- **SC-01 / R-01, R-03, R-05:** A manager uploads `договір.pdf` (2 MB) to an owned client: the list shows it with size, date and the manager; the history has «Файл додано: договір.pdf».
- **SC-02 / R-01:** An empty file, a file over 100 MB or the 501st file is refused with a Ukrainian message; nothing is stored.
- **SC-03 / R-04, R-05:** Deleting the file hides it from the list, writes «Файл видалено», removes the CDN object; opening it after that is 404.
- **SC-04 / R-07:** A manager lists, opens, uploads and deletes files of another manager's client; a file id of another client is 404.
- **SC-05 / R-06:** Merging client B into A moves B's files to A.
- **SC-06 / R-02:** When saving fails after the upload, the CDN object is deleted.
- **SC-07 / R-09:** Opening a PDF returns its bytes with the PDF type and the original name; a `.xlsx` is sent as an attachment.

## Design

DDD: `Customer` stays the aggregate root; the file is a part of it, changed only through root methods.

- Domain `Customers/`:
  - `Files/CustomerFile` (entity, `CustomerFileId` in `Identifiers/`): `PublicId`, `CustomerId`, `Name`, `ContentType`, `Bytes`, `StorageKey`, `UploadedBy` (`UserId`), `UploadedAt`, `DeletedAt`, `DeletedBy`. Created only by the root.
  - `Files/Customer.Files.cs` (partial root): `AddFile(ChangeAuthor, name, contentType, bytes, storageKey, now)` → `DomainResult<CustomerFile>`, `RemoveFile(ChangeAuthor, filePublicId, now)` → `DomainResult<CustomerFile>`; both write the history line and raise `CustomerFileChanged`. `MergeFrom` moves the not deleted files. Errors in `CustomerErrors` (`crm.file_*`, `crm.files_too_many`: the module keeps its legacy `crm.` prefix until CP-001 TS-10 renames them all).
  - A command loads the client row with `FOR UPDATE` (the race guard of the limit and of a double delete) and only its not deleted files, never the rest of the card.
- Application:
  - `Abstractions/Customers/Files/`: `ICustomerFileStorage` (CDN), `ICustomerFileStore` (write: lock, change, save), `ICustomerFileReadRepository`, `CustomerFileView`.
  - `Features/Customers/Commands/UploadCustomerFile/` and `DeleteCustomerFile/` (command, handler, FluentValidation validator with Ukrainian messages).
  - `Features/Customers/Queries/GetCustomerFiles/` (projection) and `GetCustomerFileContent/`; `Shared/Specs/ExistingCustomerIdSpec` (no owner scope).
- Infrastructure: `Adapters/Media/CustomerFileStorage` over `ICdnStorage` (new edge Counterparties → Media.Contracts, no cycle); `Persistence/Repositories/CustomerFiles/` (store, read repository); `Persistence/Configurations/CustomerTimeline/CustomerFileConfiguration` (table `counterparties.CustomerFiles`, partial index `(CustomerId, UploadedAt)` where not deleted, unique `PublicId`); migration `AddCustomerFiles` (additive; rollback: its `Down`).
- Api: `Endpoints/Customers/{GetCustomerFiles,UploadCustomerFile,GetCustomerFileContent,DeleteCustomerFile}/` and the group `CustomerFilesEndpoints` (`api/counterparties/customers/{customerId:guid}/files`); contract regenerated (additive).
- Admin (brevi-web, separate PR): tab «Файли N» in the client card: table (name, size, uploaded, who, actions «Відкрити», «Завантажити», «Видалити» with confirmation), button «Додати файли» (several files, one request each, progress and error per file, the button locked while uploading). Code in `libs/admin/counterparties` by layers: `data-access` (typed `openapi-fetch` calls), `model` (view mapping, size format), `feature` (`components/customer-files/`, `hooks/customer-files/`).

## Tasks

- **TS-01:** tests first: domain (add, limits, remove, history lines, merge), handlers SC-01–SC-07 with a fake storage, validators, endpoint access and rate-limit snapshot.
- **TS-02:** domain, application, infrastructure, migration, endpoints, OpenAPI contract.
- **TS-03:** Admin tab in brevi-web after the contract is on `master` (`contracts:sync`), tests first.
- **TS-04:** one audit at the end, backend and frontend separately; system, module and feature maps and this card updated.

## Owner steps after merge

Sync fork brevi-api (runs the migration `AddCustomerFiles`), Retry build of the admin. Юлія checks «Контрагенти → Клієнти → картка → Файли».

## Evidence (2026-12-19)

- Unit: `dotnet test tests/UnitTests/UnitTests.csproj --filter FullyQualifiedName~UnitTests.Counterparties` — 82 passed (`Customers/Files/`: rules, handlers, validator; activity).
- PostgreSQL: `dotnet test tests/IntegrationTests/IntegrationTests.csproj --filter FullyQualifiedName~IntegrationTests.Counterparties` with a local PostgreSQL 16 — 23 passed (`CustomerFilePersistenceTests`: SC-01, SC-03, SC-04, SC-05, migration applied).
- Architecture: 161 passed; Host API (endpoint snapshot, rate limits, OpenAPI rules): 104 passed; `python3 tools/docs/check_module_maps.py` clean.

## Final audit (2026-12-19)

Backend, against the module rules and the DDD checklist:

- Aggregate: `CustomerFile` is a part of the `Customer` root; it is created by the root only (`internal Create`, `DomainResult`), deleted through `RemoveFile`, and the 500-file limit is checked in the root under the client row lock. Typed id `CustomerFileId` (`readonly record struct`).
- CQRS: the list and the content read projections (`CustomerFilesSpec`, `CustomerFileSourceSpec`), never the write aggregate; the command side loads only the client row and its not deleted files.
- Boundaries: the only new edge is `Counterparties.Infrastructure` → `Media.Contracts` (`ICdnStorage`) behind the Application port `ICustomerFileStorage`; no cycle (`ArchitectureTests` green).
- Folders: every touched folder holds at most six files; one type per file; FluentValidation messages in Ukrainian; errors keep the module's `crm.` prefix (`ErrorTests`).
- API: operation ids, summaries, typed reads (content is a listed bodiless read), rate limits and access actions in the endpoint snapshot; OpenAPI regenerated.
- Docs: feature card, module, system, feature and database maps updated; `check_module_maps.py` clean.

Open points, not defects: the card itself (other tabs) keeps the owner scope for a Manager; only «Файли» is shared. A file over 20 MB opens through a CDN redirect, so its CDN address is visible to whoever opened it (the same exposure as production task files).
