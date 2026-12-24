# CP-002 — Full client cards from KeepinCRM and the card's change history

**Status:** implemented 2026-12-13. **Module:** Counterparties, schema `counterparties`. **Asked by:** the client (Юлія, message 45, item 1) through the owner, 2026-12-13.

The KeepinCRM transfer brought only a name and one «KeepinCRM» contact with every phone of the client mixed together. The client wants the whole card: every phone, each contact person separately with their own phones, every note and comment, and the date the client was created in KeepinCRM (the transfer date must not replace it). After that Brevi itself keeps when the card was created and every change of it: when, who and what, visible in the card.

## Source

`GET https://api.keepincrm.com/v1/clients?page=N&q[lead_false]=true` (unchanged, [CRM-002](../../crm/002-keepincrm-clients/README.md)). The parser reads more of each row; every field is optional, because no live answer could be read from the cloud (no key there):

| KeepinCRM field | Brevi |
| --- | --- |
| `created_at` (else `created`, `createdAt`; ISO text or Unix seconds) | the client's `CreatedAt` |
| `person`, `phones`/`phone`, `emails`/`email` | the main contact |
| `contacts[]` (else `contacts_attributes[]`): `id`, `person`/`name`/`full_name`, `position`/`post`, `phones`, `emails`/`email` | one contact each |
| `comment` (else `note`, `description`) | note «Коментар» |
| `comments[]`, `notes[]`: text/`body`/`comment`/`content`/`text`, `id`, `created_at`, author `user.name`/`author`/`user_name` | one note each |
| `custom_fields` (array of `{name, value}` or an object), `source` (`name` or text) | note «Додаткові поля», one line «Назва: значення» each |
| `custom_fields` named «…діяльн…»/«…деятельн…» and «…працівник…»/«…робітник…» (also «співробітник»)/«…сотрудник…»/«…работник…» | also the card's own «Вид діяльності» and «Кількість працівників» (R-09) |
| `main_responsible` name | the card's «Відповідальний менеджер» (R-10); also «Відповідальний у KeepinCRM» in the note «Додаткові поля» |

**Checked 19.12.2026 against KeepinCRM's published API** (swaggerhub `KeepInCRM/keepincrm-api`, version 1.2-oas3): a client has `id`, `company`, `person`, `email`, `phones[]`, `comment`, `source{name}`, `main_responsible{name}`, `tag_names[]`, `custom_fields[{name, value}]` and `contacts[{fullname, email, phones[], custom_fields[]}]`; the creation date is `registered_at` (the list filters on `q[registered_at_gteq]`). The parser now reads `registered_at` first, a contact's `fullname`, its position from the contact field «Посада», and adds «Відповідальний у KeepinCRM», «Теги» and every other contact field («Ім'я — Поле: значення») to the note «Додаткові поля». The API has **no read of a client's journal** (notes, comments with their own dates and authors, and the edit history): only `POST /clients/{id}/comments` writes one. So the journal and KeepinCRM's edit history cannot be brought over by the sync; the client's `comment` is the one note it gives, dated with the client's creation.

The sync result reports `withoutCreatedAt`: when it equals `received`, KeepinCRM does not send a creation date under these names, and the parser needs the real field name (one look at a live answer).

## Rules

- **R-01 (creation date):** A client created from KeepinCRM takes KeepinCRM's creation date. A client already in Brevi takes it on the next sync when it is earlier than the one stored (the transfer date). A date in the future is ignored. It is not a change of the card: no revision, no history line. A client created in Brevi keeps its own creation time.
- **R-02 (contacts):** The client's own person and phones/e-mails are the main contact; each `contacts[]` entry is its own contact with its own phones and e-mails. An entry with the same name as the client's person adds its channels to the main contact instead of making a second one. Each is linked to KeepinCRM by a source key `keepincrm:<clientId>:client` or `keepincrm:<clientId>:contact:<id>` (without an id, the normalized name). At most 10 valid distinct channels per contact; values Brevi cannot accept are skipped.
- **R-03 (notes):** Notes from KeepinCRM are kept under a source key per client (`keepincrm:<clientId>:comment`, `:note:<id or text hash>`, `:fields`). A repeat adds nothing; a changed KeepinCRM text updates its note. Notes are never deleted by the sync. They are read-only in Brevi.
- **R-04 (Brevi edits win):** The sync remembers what it last wrote (a fingerprint of name, kind and active on the client, and of name, position, active and channels on each contact). When the value in Brevi no longer matches it, somebody changed it in Brevi, and the sync leaves that client's details or that contact as they are. The result counts them as `keptBreviEdits`. A client or contact without a fingerprint (synced before this change) is updated once and fingerprinted.
- **R-05 (no duplicates):** A client is matched by every KeepinCRM identity it holds, so a client merged from two KeepinCRM clients is not created again. Its details follow the first (lowest) KeepinCRM id; the others add contacts, notes and an earlier creation date. A KeepinCRM contact that disappeared is marked not used (unless edited in Brevi). Repeating the same data changes nothing.
- **R-06 (history):** Every change of a card writes one history line in the same transaction: time, author (a staff account, or «KeepinCRM» for the sync), action (`Created`, `Imported`, `Changed`, `ContactAdded`, `ContactChanged`, `Merged`) and the changed fields with before and after («Назва», «Тип», «Юридична назва», «ЄДРПОУ / ІПН», «Активний»; for a contact «Ім'я», «Посада», «Телефони», «E-mail», «Активний», «Основний»). History is kept for the life of the client (unlike «Журнал дій», which keeps one year). Only changes from this release on are in it.
- **R-06a (creation line, 19.12.2026):** The oldest line of the history is always «Створено картку» at the client's `CreatedAt`. A card created in Brevi since 13.12.2026 has it stored; for any other card (created earlier, or from KeepinCRM) the history query adds it at read time, by «KeepinCRM» for a KeepinCRM client, else «Невідомо (до 13.12.2026)», and counts it in `total`. Later changes are separate lines with their date and time and never move the creation date.
- **R-09 (activity and employees, 21.12.2026, table items 61, 62):** A client card has its own «Вид діяльності» (text up to 200) and «Кількість працівників» (up to 50 characters: a number or a range as written, such as «40–100»; it must hold a number, and a range «від–до» must not go down; never turned into one number). Both are shown in the card and the list, edited in «Редагувати клієнта», changed through `Revise` (history lines «Вид діяльності», «Кількість працівників», and «Журнал дій»), and the list's search finds a client by its activity (the `SearchText` column now includes it). The KeepinCRM sync fills them from the client's custom fields of those names for the client whose details it owns, **each field on its own** (24.12.2026, table item 62): a field staff set, changed or cleared in Brevi is kept (`ActivityTypeKeptByStaff`, `EmployeeCountKeptByStaff`), the other one still follows KeepinCRM, and an empty KeepinCRM value never clears a filled field. A KeepinCRM employee count Brevi cannot accept is skipped and the activity is still taken. The fields also stay in the note «Додаткові поля». API: `CustomerInput.profile {activityType, employeeCount}` (null keeps both), `CustomerDetail` and `CustomerSummary` gain `activityType` and `employeeCount`. Migration `AddCustomerProfile` (three nullable columns; `SearchText` is dropped and generated again with its index). Migration `AddCustomerProfileStaffEdits` adds the two flags and sets them from the card history (a staff change of the field, or a value the sync never wrote); the column `ProfileSourceFingerprint` is no longer read and is dropped by a later migration, so the previous release keeps working. Rollback: its `Down` drops the flags.
- **R-10 (responsible manager, 21.12.2026, table item 29):** A client card has its own «Відповідальний менеджер»: a Brevi staff account (role Manager or Admin, active) kept as `ResponsibleUserId` without a foreign key, with its name as saved (`ResponsibleName`, up to 200). It is shown in the card and the list, chosen in «Редагувати клієнта» from `GET /api/counterparties/customers/responsibles` (never typed), and changed through `Revise` (history line «Відповідальний менеджер», «Журнал дій»). It does NOT decide who may open the card: that stays `OwnerId`. The KeepinCRM sync takes the client's `main_responsible` for the client whose details it owns: the Brevi employee of the same name (case, spaces, word order and apostrophe ignored; a name two employees share matches no one), else the name alone; with its own fingerprint (`ResponsibleSourceFingerprint`), so a choice made in Brevi is kept, and a client KeepinCRM gives no responsible keeps its own. The form: `CustomerInput.responsible {userId}` (null keeps it; `userId` null clears a chosen employee but keeps a KeepinCRM name that matched no one; the same account keeps its saved name; another account must be active, else `crm.customer_responsible_not_found`). `CustomerDetail` gains `responsibleUserId` and `responsibleName`, `CustomerSummary` `responsibleName`. Migration `AddCustomerResponsible` (three nullable columns).
- **R-07 (reading):** `GET /api/counterparties/customers/{customerId}/history?page&pageSize` (newest first, 20 by default, at most 100) and `GET /api/counterparties/customers/{customerId}/notes` (newest first, at most 500) use the same access as the card (`Counterparties` read; a Manager only owned clients). The detail gains `createdAt`. The author's name comes from Identity at read time (`IActivityActorNames`), else «Користувач #id».
- **R-08 (rate limit and idempotency):** both reads are cheap signed-in GETs under the global soft limit; nothing new writes from the outside (the sync keeps its read lock and dry run).

## Scenarios

- **SC-01 / R-01, R-02, R-03:** A new KeepinCRM client with a creation date, two phones, two contact persons with their own phones, a comment, two notes and custom fields becomes a client with that creation date, three contacts and four notes; the history has one «Imported» line by KeepinCRM.
- **SC-02 / R-01:** An existing linked client created at transfer time gets the earlier KeepinCRM date; a later or future date changes nothing.
- **SC-03 / R-04:** A client renamed in Brevi and a contact whose phone was changed in Brevi stay as they are after a sync with other KeepinCRM values; an untouched contact of the same client still updates.
- **SC-04 / R-05:** Running the same data twice changes nothing (no revision, no history, no new notes); a merged client with two KeepinCRM ids is not duplicated.
- **SC-05 / R-06:** Renaming a client by a staff member writes a history line with that account and «Назва: старе → нове»; a contact edit writes the changed contact fields.
- **SC-07 / R-09:** «Папір-Мал ТОВ» with KeepinCRM fields «Вид діяльності: Виробництво паперу та картону» and «Кількість працівників: 40-100» gets both on its card; a manager's change of them is kept by the next sync; searching the list for «картону» finds it.
- **SC-08 / R-10:** «Папір-Мал ТОВ» whose KeepinCRM main responsible is «Коваль Олена» gets the Brevi manager «Олена Коваль» as «Відповідальний менеджер»; a manager who picks another employee in «Редагувати клієнта» keeps that choice after the next sync; the history shows «Відповідальний менеджер: Олена Коваль → …».
- **SC-06 / R-02:** The parser reads contacts, notes, custom fields and the creation date in their different shapes.

## Design

DDD: `Customer` stays the aggregate root; every rule below is a root method.

- Domain `Customers/`:
  - `History/CustomerChange` (entity, `CustomerChangeId`), `CustomerFieldChange` (value object, `readonly record struct`), `ChangeAuthor` (value object: staff `UserId` or `KeepinCRM`), `CustomerChangeActions`. The root keeps new lines in an append-only collection that is never loaded with it; reads go through the query side (CQRS).
  - `Notes/CustomerNote` (entity, `CustomerNoteId`, `SourceKey`, `Text` up to 4000, `WrittenAt`, `AuthorName`), at most 500 per client.
  - `Sources/SourceFingerprint` (value object), `Sources/Customer.Sources.cs` (partial root: `KeepOriginalCreation`, `SyncDetails`, `SyncContact`, `RetireSourceContact`, `KeepSourceNote`). `CustomerContact` gains `SourceKey` and `SourceFingerprint`, `Customer` gains `SourceFingerprint`.
  - `Revise`, `SaveContact` and `MergeFrom` take a `ChangeAuthor`; `Create` takes one (default: the owner).
- Application: `Features/Customers/Queries/GetCustomerHistory/`, `GetCustomerNotes/`; the sync's `Results/` split into `Source/` (snapshot records) and `Mapping/` (target, contacts, notes).
- Infrastructure: parser split into `Clients/Parsing/` (row, contacts, notes, dates), configurations `CustomerChangeConfiguration` (changes as `jsonb`), `CustomerNoteConfiguration`, migration `AddCustomerHistoryAndNotes` (tables `CustomerChanges`, `CustomerNotes`, columns `SourceKey`, `SourceFingerprint`; it sets `SourceKey` of the old «KeepinCRM» contacts from the client's KeepinCRM id). Rollback: the migration's `Down`.
- Api: `Endpoints/Customers/GetCustomerHistory/`, `GetCustomerNotes/`, contract regenerated (additive).
- Admin (brevi-web): the client card shows «Створено» in the header and two tabs «Нотатки» and «Історія змін» (date and time, who, what: field, was, became).

## Tasks

- **TS-01:** tests first: domain (history, fingerprints, notes, creation date), sync scenarios SC-01–SC-04, parser SC-06, history query.
- **TS-02:** domain, sync, parser, persistence and migration, endpoints, contract.
- **TS-03:** Admin card tabs in brevi-web after the contract is on `master`.
- **TS-04:** audit BE and FE, maps and feature cards.

## Owner steps after merge

Sync fork brevi-api (runs the migration), Retry build of the admin, then «Контрагенти → Клієнти → Оновити з KeepinCRM» (or wait for the daily `keepin-clients` step at 09:00). If the result says every client is `withoutCreatedAt`, send one live answer of `GET /v1/clients?page=1` so the field name can be fixed.
