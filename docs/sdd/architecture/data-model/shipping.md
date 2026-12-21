# Shipping schema

Code model reviewed 2026-12-19. `Shipping.Infrastructure.Persistence.ShippingDbContext` owns schema `shipping`; migration history is `shipping.__EFMigrationsHistory`. Migration `InitialShipping` creates the tables ([SHP-001](../../specs/shipping/001-customer-shipments/README.md)). No foreign keys to other schemas: `CustomerId` is the internal id of a Counterparties client, resolved from its public id through `Counterparties.Contracts`.

| Table | Identity / relationships / purpose |
| --- | --- |
| AddressBooks | PK Id (UUID v7). CustomerId (unique: one book per client), CreatedAt, UpdatedAt, Version (concurrency token) |
| DeliveryAddresses | PK Id (UUID v7). AddressBookId (FK, cascade). Kind (smallint), City (≤ 100), Point (≤ 200), RecipientName (≤ 150), RecipientPhone (12 digits), Label (≤ 100), Comment (≤ 500), IsDefault, RequestId (unique when set) and RequestHash, CreatedAt, UpdatedAt |
| Shipments | PK Id (UUID v7). CustomerId (indexed), WaybillNumber (14 digits, unique), SentOn, Seats, Comment (≤ 500), the address copy (AddressKind, AddressCity, AddressPoint, AddressRecipientName, AddressRecipientPhone, AddressLabel, AddressComment), the receiver's legal entity as it was when chosen (LegalEntityId, LegalEntityName ≤ 500, LegalEntityTaxCode ≤ 80, all null when not chosen; `AddShipmentLegalEntity`, [CP-004](../../specs/counterparties/004-customer-legal-entities/README.md)), State (smallint), StatusCode (≤ 10), StatusText (≤ 300), ScheduledOn, ReceivedAt, CheckedAt (index State, CheckedAt for the task), RequestId (unique when set) and RequestHash, CreatedAt, UpdatedAt, Version |
| TrackingSyncs | PK Id (always 1). LastRunAt, LastChecked, LastChanged, LastError (≤ 500), Version: the last run of «Статуси Нової пошти» |
| OutboxMessages | The module's outbox: «Журнал дій» events of addresses and shipments |
