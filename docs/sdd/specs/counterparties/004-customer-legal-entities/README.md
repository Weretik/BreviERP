# CP-004 — Several legal entities and names in one client card («Юридичні особи та назви»)

**Status:** backend implemented 2026-12-21; Admin block and entity choice in brevi-web. **Module:** Counterparties, schema `counterparties`; the chosen entity is stored by Deals, Shipping and Accounting. **Asked by:** the client (Юлія, sheet «Бреви CRM — правки и приёмка», row 59) through the owner.

One client often works through several legal entities: «Папір-Мал» receives the goods and «Папір Продакт» pays. Today they are two cards, or the second payer is lost. The card gets the block «Юридичні особи та назви»: every legal entity with its own requisites and every other name the client is known by. All deals, payments and shipments stay in the common card, and each record shows which entity it was with. This is not the merge of duplicates: a merge (CP-001) joins two cards that should never have been two.

## Rules

- **R-01 (entity):** A legal entity has an official name (required, up to 500 characters), ЄДРПОУ/ІПН (8, 10 or 12 digits), IBAN (`UA` and 27 digits) and an address; only the name is required. At most 30 entities per card. One of them is primary: the card's own «Юридична назва» and «ЄДРПОУ/ІПН» repeat it, so КП, prints and the previous release keep working. The first entity becomes primary; when the primary one is removed, the oldest of the others takes its place. The migration makes the requisites a card already has its primary entity. A code saved before the format rule stays valid until it is changed.
- **R-02 (alternative name):** A name without requisites («Паперова фабрика»), up to 300 characters, at most 30 per card, not repeated in the card (letter case, apostrophes and spaces ignored).
- **R-03 (one code, one client):** A code belongs to one client. Saving a code that another card has is refused (409) with the name of that card; two people saving it at once are ordered by an advisory lock on the code. Old duplicate cards with the same code stay as they are until somebody merges them or changes the code.
- **R-04 (search and matching):** The client list, the client lookup of every form and the old-record links (`FindLinkKeysAsync`) use every entity name, code and alternative name; a client comes once. A name that two cards share links old records to neither. A bank line is matched by the entity's code and keeps that entity; when two cards have the code, the line gets the state `AmbiguousClient` and cannot be booked until a person chooses the client.
- **R-05 (choice and snapshot):** A deal, a shipment and an income or expense may name the client's entity (optional: old records have none). It must belong to the chosen client. The record keeps the entity's id, name and code as they were when chosen; a later rename or removal in the card changes no record, and saving the record again keeps its copy until another entity is chosen.
- **R-06 (one common history):** The card's deals, payments («Взаєморозрахунки», the operations filter by client) and shipments include those of the clients merged into it, each record once.
- **R-07 (merge):** A merge moves the entities and names of the merged card to the survivor; the survivor's primary entity stays primary, an entity with a code the survivor already has is not doubled, and the merged card's own name becomes an alternative name.
- **R-08 (access):** Changes need the `counterparties` page with the Edit action and follow the card's owner scope. The names are read (`GET …/names`) with any of `counterparties`, `deals`, `shipments`, `accounting`, because those forms choose an entity; there is no owner scope for this read, as in the client lookups of those forms. No new page.
- **R-09 (history):** Each change writes one «Історія змін» line (added, changed with the fields before and after, removed) and one «Журнал дій» entry, in the same transaction, and raises the card's revision.
- **R-10 (idempotency and rate limit):** Every change takes `requestId` (the module's mutation journal: a repeat returns the first answer) and `expectedRevision` (409 on a stale card). Cheap signed-in calls: the global soft limit is enough.

Not covered: КП and manager tasks do not name an entity; a client is not split back into two cards.

## Scenarios

- **SC-01 / R-01, R-04:** «Папір-Мал» gets the entity «ТОВ «Папір Продакт»», 12345678. Search by either name or either code opens the same card, once.
- **SC-02 / R-03:** The code 12345678 saved in another card is refused and names «Папір-Мал»; of two saves at once exactly one wins.
- **SC-03 / R-02, R-04:** Two cards with the same alternative name: old records with that name go to neither.
- **SC-04 / R-04, R-05:** A bank payment with 12345678 goes to «Папір-Мал» with the entity «Папір Продакт». With an old duplicate card the line waits for a choice and is not booked.
- **SC-05 / R-05:** A deal with an entity keeps its name and code after the entity is renamed or removed; an entity of another client is refused. The same for a shipment and an operation.
- **SC-06 / R-06:** A payment and a shipment of a client merged into the card are in the card's history once.
- **SC-07 / R-01:** The migration turns existing requisites into one primary entity per card and leaves cards without requisites alone.
- **SC-08 / R-07, R-09:** A merge moves entities and names; the history and «Журнал дій» list each change.

## Design

- Domain `Counterparties.Domain/Customers/`: `LegalEntities/` (`CustomerLegalEntity`, value object `LegalEntityDetails`, `Customer.LegalEntities.cs`) and `Aliases/` (`CustomerAlias`, `Customer.Aliases.cs`), parts of the `Customer` root, changed only through it. `CustomerLegalEntityId` is a shared-kernel id (`BuildingBlocks.Domain/Identifiers/People/`), because Deals, Shipping and Accounting store it ([ADR-0020](../../../architecture/decisions/0020-shared-kernel-ids-across-modules.md)).
- Application: commands `SaveLegalEntity`, `RemoveLegalEntity`, `SaveCustomerAlias`, `RemoveCustomerAlias` over `ICustomerMutationStore`; queries `GetCustomerNames`, `FindLegalEntity`, `GetCustomersByTaxIds` (projections).
- Contracts: `ICustomerLegalEntityDirectory` (an entity by id; clients by tax code, a shared code comes twice) for Deals, Shipping and Accounting. No new module edge.
- Api: `Endpoints/CustomerNames/`, group `/api/counterparties/customers/{customerId}/names` with `legal-entities` and `aliases`.
- Storage: tables `CustomerLegalEntities` and `CustomerAliases` (trigram search, index on the code) and nullable `LegalEntityId`, `LegalEntityName`, `LegalEntityTaxCode` on `deals.Deals`, `shipping.Shipments`, `accounting.Transactions` and `accounting.BankStatementLines` (with `AmbiguousClient`). All four migrations are additive, so the previous release keeps working; `AddDealLegalEntity` rebuilds the computed `SearchText` of deals.

## Tasks

- **TS-01:** tests first: domain rules, entity choice in the three modules, search, race, migration.
- **TS-02:** Counterparties: domain, application, infrastructure, endpoints, contract.
- **TS-03:** Deals, Shipping, Accounting: choice, snapshot, bank matching.
- **TS-04:** Admin (brevi-web): block in «Огляд», choice in the deal, shipment, operation and bank line forms, «Юрособа» in lists.
- **TS-05:** one audit at the end, backend and frontend separately; maps and feature cards.

## Known limits

- A shipment made for a card that was merged later is shown in the survivor's card, but editing it may be refused: its address belongs to the merged card's address book.
- Finance reports filtered by a client count the exact client, not the merged ones.

## Evidence (2026-12-21)

- Unit: Counterparties, Deals, Shipping and Accounting (`Counterparties/Customers/Names/`, `DealLegalEntityTests`, `ShipmentLegalEntityTests`, `Accounting/LegalEntities/`).
- PostgreSQL: `IntegrationTests.Counterparties` (`Customers/Names/`: SC-01, SC-02 with a race, SC-03, SC-07, SC-08), `IntegrationTests.Deals` (migration up and down), `IntegrationTests.Crm`.
- `ArchitectureTests`, `HostApiTests` (endpoint snapshot, rate limits, OpenAPI rules) and `python3 tools/docs/check_module_maps.py`.

## Final audit (2026-12-21)

Backend, against the module rules and the DDD checklist:

- Aggregate: entities and names are parts of the `Customer` root, created and changed only through it; the limits, the single primary entity and the duplicates are checked in the root; ids are typed, values are `readonly record struct` with `Create` returning `DomainResult`.
- Boundaries: the three modules read entities only through `Counterparties.Contracts` behind their own ports; no new edge, no cycle, no foreign key between schemas.
- CQRS: reads are projections; a command saves once; the code race has a named guard (advisory lock per code), documents have none to guard.
- Folders and files: at most six files per folder, one use case per folder; the endpoint group is its own feature folder `CustomerNames/`.
- Found and fixed in the audit: the rollback of `AddDealLegalEntity` dropped a column the computed `SearchText` still read; the client's payments did not include merged clients.
