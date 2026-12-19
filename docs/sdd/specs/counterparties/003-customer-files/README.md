# CP-003 — Files of a client card («Файли»)

**Status:** planned 2026-12-19, waits for the owner's approval. **Module:** Counterparties, schema `counterparties`. **Asked by:** the client (Юлія, letter of 2026-12-19, item 4; sheet «Бреви CRM — правки и приёмка», row 4) through the owner.

A manager keeps the client's documents (contracts, requisites, layouts, photos, price lists) in KeepinCRM next to the client. Brevi has no place for them. The client card gets a tab «Файли»: several files of any type, each with its name, size, the date and who uploaded it; open or download, delete.

Decided with the owner 2026-12-19: part of the Counterparties module (no new module), files stored where the files of production tasks are (the Brevi CDN through `Media.Contracts.Storage.ICdnStorage`).

## Rules

- **R-01 (upload):** One request uploads one file; the Admin sends several files one after another. Any type. At most 100 MB per file (the same limit as a production task file, `ProductionOrderFile.MaxBytes`); an empty file is refused. The name is the browser's file name without a folder path, up to 255 characters. At most 500 files per client (not deleted ones).
- **R-02 (storage):** The file goes to the CDN under `/counterparties/customers/<customer publicId>/<random id><safe extension>`; the random id makes the address impossible to guess. If saving the row fails, the uploaded object is deleted (best effort), as in production files.
- **R-03 (who and when):** Each file keeps who uploaded it (staff `UserId`; the name comes from Identity at read time, as in the history) and when (`UploadedAt`, UTC).
- **R-04 (delete):** Delete hides the file from the card at once (soft delete: `DeletedAt`, `DeletedBy`) and then removes the object from the CDN; a CDN leftover is only logged. A deleted file cannot be opened.
- **R-05 (history):** Upload and delete each write one «Історія змін» line in the same transaction: actions `FileAdded` and `FileRemoved`, field «Файл» with the name.
- **R-06 (merge):** When two clients are merged, the files of the merged client move to the one that stays.
- **R-07 (access):** The same access as the card: «Права доступу» key `counterparties` (no new page). Reading the list and opening a file need view; upload and delete need the `Edit` action. A Manager works only with owned clients, Admin with all. A file of another client, or a deleted one, is 404.
- **R-08 (reading, CQRS):** The list is a projection of the not deleted files, newest first, without loading the `Customer` aggregate. The card detail gains `filesCount` for the tab label.
- **R-09 (opening):** `GET …/files/{fileId}/content` streams the bytes through the API with the original name in `Content-Disposition` (inline for PDF and pictures, attachment for the rest), so the access check always applies and the CDN address is not shown.
- **R-10 (rate limit and idempotency):** upload and content name the `Upload` policy; the list and delete are cheap signed-in calls under the global soft limit. Uploads take no `requestId`: under the [idempotency rules](../../../standards/idempotency-rules.md) a file upload is an admin create without a natural key, the button is locked while the request runs, and a double file can be deleted. Delete of a deleted file is 404, never 500.

## Scenarios

- **SC-01 / R-01, R-03, R-05:** A manager uploads `договір.pdf` (2 MB) to an owned client: the list shows it with size, date and the manager; the history has «Файл додано: договір.pdf».
- **SC-02 / R-01:** An empty file, a file over 100 MB or the 501st file is refused with a Ukrainian message; nothing is stored.
- **SC-03 / R-04, R-05:** Deleting the file hides it from the list, writes «Файл видалено», removes the CDN object; opening it after that is 404.
- **SC-04 / R-07:** A manager cannot list, open, upload or delete files of another manager's client (404); Admin can.
- **SC-05 / R-06:** Merging client B into A moves B's files to A.
- **SC-06 / R-02:** When saving fails after the upload, the CDN object is deleted.
- **SC-07 / R-09:** Opening a PDF returns its bytes with the PDF type and the original name; a `.xlsx` is sent as an attachment.

## Design

DDD: `Customer` stays the aggregate root; the file is a part of it, changed only through root methods.

- Domain `Customers/`:
  - `Files/CustomerFile` (entity, `CustomerFileId` in `Identifiers/`): `PublicId`, `CustomerId`, `Name`, `ContentType`, `Bytes`, `StorageKey`, `UploadedBy` (`UserId`), `UploadedAt`, `DeletedAt`, `DeletedBy`. Created only by the root.
  - `Files/Customer.Files.cs` (partial root): `CanAddFile()`, `AddFile(ChangeAuthor, name, contentType, bytes, storageKey, now)` → `DomainResult<CustomerFile>`, `RemoveFile(ChangeAuthor, filePublicId, now)` → `DomainResult<CustomerFile>`; both write the history line. `MergeFrom` moves files. Errors in `CustomerErrors` (`FileNotFound`, `TooManyFiles`, `FileEmpty`, `FileTooLarge`).
  - Only not deleted files of the one file in question are loaded for a command (filtered collection load), never the whole list.
- Application:
  - Port `Abstractions/Customers/Files/ICustomerFileStorage` (upload, delete, download).
  - `Features/Customers/Commands/UploadCustomerFile/` and `DeleteCustomerFile/` (command, handler, FluentValidation validator with Ukrainian messages).
  - `Features/Customers/Queries/GetCustomerFiles/` (projection view) and `GetCustomerFileContent/`.
- Infrastructure: `Integrations/Media/CustomerFileStorage` over `ICdnStorage`; `Persistence/Configurations/CustomerTimeline/CustomerFileConfiguration` (table `counterparties.CustomerFiles`, index `(CustomerId, DeletedAt)`, unique `PublicId`); migration `AddCustomerFiles` (additive; rollback: its `Down`).
- Api: `Endpoints/Customers/Files/{GetCustomerFiles,UploadCustomerFile,GetCustomerFileContent,DeleteCustomerFile}/` and a `CustomerFilesEndpoints` group `api/counterparties/customers/{customerId:guid}/files`; contract regenerated (additive).
- Admin (brevi-web, separate PR): tab «Файли N» in the client card: table (name, size, uploaded, who, actions «Відкрити», «Завантажити», «Видалити» with confirmation), button «Додати файли» (several files, one request each, progress and error per file, the button locked while uploading). Code in `libs/admin/counterparties` by layers: `data-access` (typed `openapi-fetch` calls), `model` (view mapping, size format), `feature` (`components/customer-files/`, `hooks/customer-files/`).

## Tasks

- **TS-01:** tests first: domain (add, limits, remove, history lines, merge), handlers SC-01–SC-07 with a fake storage, validators, endpoint access and rate-limit snapshot.
- **TS-02:** domain, application, infrastructure, migration, endpoints, OpenAPI contract.
- **TS-03:** Admin tab in brevi-web after the contract is on `master` (`contracts:sync`), tests first.
- **TS-04:** one audit at the end, backend and frontend separately; system, module and feature maps and this card updated.

## Owner steps after merge

Sync fork brevi-api (runs the migration `AddCustomerFiles`), Retry build of the admin. Юлія checks «Контрагенти → Клієнти → картка → Файли».
