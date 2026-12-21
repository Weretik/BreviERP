# Shipping «Відправки»

The client card tab «Відправки»: the client's delivery addresses (Nova Poshta branch, parcel locker or courier, recipient and phone, one default) and the Nova Poshta waybills (ТТН) sent to the client, each with a copy of the address it went to, seats, comment and the status Nova Poshta reports. «Оновити статус» asks Nova Poshta about one waybill at once; the background task «Статуси Нової пошти» asks every hour about unfinished waybills of the last 60 days. «Адміністрування → Нова пошта» shows whether the key is set and the last run. Waybills are made in the Nova Poshta cabinet; Brevi only reads statuses. Without the key `nova-poshta-api-key` addresses and waybills work and statuses are off. [SDD](../../specs/shipping/001-customer-shipments/README.md), [ADR-0027](../../architecture/decisions/0027-shipping-module.md), [contract](../../contracts/openapi.json), [tables](../../architecture/data-model/shipping.md), [connection runbook](../../operations/configuration/nova-poshta.md). Access: page `shipments` (view: the tab and «Оновити статус»; create, edit, delete addresses and waybills; defaults Admin and Manager) and page `nova-poshta-settings` (view; default Admin); the Director always passes.

A shipment may name which of the client's legal entities received it (`legalEntityId`, optional; a copy of its name and code), and the tab lists the shipments of clients merged into the card too ([CP-004](../../specs/counterparties/004-customer-legal-entities/README.md) R-05, R-06; `ShipmentLegalEntity`, `Shared/ShipmentLegalEntities.cs`, `ShipmentLegalEntityTests`).

| Use case | HTTP (under `/api/shipping`) | operationId | Access |
| --- | --- | --- | --- |
| `GetCustomerAddresses` | GET `customers/{customerId}/addresses` | `getCustomerAddresses` | `shipments` view |
| `CreateDeliveryAddress` | POST `customers/{customerId}/addresses` (`requestId`) | `createDeliveryAddress` | `shipments` create |
| `UpdateDeliveryAddress`, `SetDefaultDeliveryAddress` | PUT `addresses/{id}`, POST `addresses/{id}/default` | `updateDeliveryAddress`, `setDefaultDeliveryAddress` | `shipments` edit |
| `DeleteDeliveryAddress` | DELETE `addresses/{id}` | `deleteDeliveryAddress` | `shipments` delete |
| `GetCustomerShipments` | GET `customers/{customerId}/shipments?filter&page&pageSize` | `getCustomerShipments` | `shipments` view |
| `CreateShipment` | POST `customers/{customerId}/shipments` (`requestId`) | `createShipment` | `shipments` create |
| `UpdateShipment` | PUT `shipments/{id}` | `updateShipment` | `shipments` edit |
| `DeleteShipment` | DELETE `shipments/{id}` | `deleteShipment` | `shipments` delete |
| `RefreshShipmentStatus` | POST `shipments/{id}/refresh` (`HeavyOperation`) | `refreshShipmentStatus` | `shipments` view |
| `GetShippingStatus` | GET `settings/status` | `getShippingStatus` | `nova-poshta-settings` view |
| `SyncShipmentStatuses` | background task `nova-poshta-tracking` (Host.Seed `NovaPoshtaTrackingTaskRunner`), off by default | — | «Фонові задачі» |

## Code structure

```text
src/Modules/Shipping/
  Shipping.Domain/Shipping.Domain/
    Addresses/        # AddressBook (aggregate, one per client, ≤ 20 addresses, one default) → DeliveryAddress, ids, errors
      Content/        # AddressContent (kind, city, point, recipient, phone, label, comment), RecipientPhone, DeliveryKind
      Events/         # DeliveryAddressRecorded for «Журнал дій»
    Shipments/        # Shipment (aggregate: waybill, details, address copy, status), WaybillNumber, ShipmentDetails, errors
      Tracking/       # TrackingState, TrackingStates (Nova Poshta code → state), WaybillStatus
      Events/         # ShipmentRecorded for «Журнал дій»
    Sync/             # TrackingSync (one row: the last run of the task)
  Shipping.Application/Shipping.Application/
    Abstractions/     # IShippingDbContext, repositories; Customers/ (ICustomerLookup); NovaPoshta/ (INovaPoshtaApi, settings)
    Features/Addresses/{Commands,Queries,Shared}/   # create (requestId), update, default, delete; the client's list
    Features/Shipments/{Commands,Queries,Shared}/   # create (requestId), update, delete; the client's page with filters
    Features/Tracking/                              # RefreshShipmentStatus, SyncShipmentStatuses, GetShippingStatus, WaybillTracker
    Features/Activity/EventHandlers/                # AddressActivity, ShipmentActivity
  Shipping.Infrastructure/Shipping.Infrastructure/
    Persistence/                 # ShippingDbContext (schema shipping, outbox), configurations, repositories, migrations
    Integrations/NovaPoshta/     # NovaPoshtaApiClient (getStatusDocuments), status parser, options, settings
    Adapters/Counterparties/     # CustomerLookup over ICustomerDirectory; ShippingCustomerUsage (ICustomerUsageSource)
  Shipping.Api/Shipping.Api/
    Endpoints/
      Addresses/                 # GetCustomerAddresses, Create/Update/SetDefault/DeleteDeliveryAddress
      Shipments/                 # GetCustomerShipments, Create/Update/DeleteShipment, RefreshShipmentStatus
      Settings/                  # GetShippingStatus
    Access/ShippingAccess.cs     # access:shipments, access:nova-poshta-settings
```

## Tests

`dotnet test tests/UnitTests/UnitTests.csproj --filter UnitTests.Shipping` (domain, commands and queries on SQLite, tracking with a fake Nova Poshta, validators, the Nova Poshta client on a fake HTTP handler, contract and access); `tests/HostApiTests` endpoint snapshot and rate limit coverage; `tests/ArchitectureTests` `ShippingDependencyTests`.
