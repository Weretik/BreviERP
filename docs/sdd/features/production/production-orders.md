# Production orders («Виробничі завдання», stages 2–3)

Managers pass their КП «під запит» to the workshop (saved or sent, since the PDF is often sent by hand; «Передати в цех» in the КП editor opens «Нове завдання» with it, and the editor lists the КП's orders through `quoteId`); the head of the workshop sees every order with the sewing rate and planned fabric; Admin and Director also see the КП price kept for reports. Changes are written to «Історія змін». Old orders of the «Цех» move in through an import; their КП prices, which the old app did not keep, come in through «Ціни КП» (only an item without a price takes one). After «Передати в цех» the head of the workshop ticks stages (ticking «Завершено» ticks every earlier stage too) and records shipments; the order closes when everything is shipped or is cancelled with a reason; files live on the CDN (any type, up to 100 MB each, any number, for the order and for each item); one Telegram message goes to the workshop group chosen in «Налаштування цеху». The client card tab «Завдання в цех» lists orders by `customerPublicId`, which Production resolves through Counterparties `ICustomerDirectory.FindLinkKeysAsync` and Crm `IQuoteReader.NumbersForCustomersAsync` (`Adapters/Crm/ProductionCustomerReader.cs`): orders keep the internal `CustomerId` copied from the КП, so the card lists orders of the client and of clients merged into it; old imported orders have no client id and are matched by their КП number or, failing that, the exact client name (19.12.2026, [CARD-001](../../specs/crm/008-counterparty-cards/README.md)). SDD: [stage 2](../../specs/production/002-production-orders/README.md), [stage 3](../../specs/production/003-order-tracking/README.md); [contract](../../contracts/openapi.json), [tables](../../architecture/data-model/production.md). The main and additional colours of an item are picked only from «Кольори» (`GET /api/production/orders/colors`; a colour the item already has stays valid on edit, [REF-006](../../specs/reference/006-fabric-colors/README.md)). The list filters by client, order period, model, fabric, colour and season, and «Зведення за моделями» (`model-summary`) groups the pieces of every filtered order by model with season and category ([PRD-010](../../specs/production/010-order-filters-model-summary/README.md)). The list sorts by number, nearest «Готово до» or order date (`sort`), the page returns the pieces of every order found (`totalQuantity`), each row lists its items with stage, fabric, main and additional colours, the kinds of «нанесення» and the shipped pieces, and the page returns the stage «конвеєр» and the overdue / due-soon counts of «Нове» orders ([PRD-011](../../specs/production/011-order-conveyor/README.md)). Each list item and card item carries its shipped pieces and `shipmentUnconfirmed` (stage «Фактично відвантажено» or later without a shipment, as old orders came over: the Admin shows «Кількість не вказана»; an item of a «Закрите» order instead counts as shipped in full without any new shipment, and «Вказати кількість» (`confirmProductionShipment`) gives the real pieces in place once, without a new write-off, [PRD-D78](../../specs/production/012-task-fabric-work-print/README.md)); a change of the planned metres is a history line «Плановий розхід тканини, м»; «Друк завдання + паспорт моделі» reads the model passports through `getProductionOrderPassports` and `getProductionItemPassport` ([PRD-012](../../specs/production/012-task-fabric-work-print/README.md)). A new order needs a client card (`customerPublicId`, required, `production.order_customer_required`): the form picks an active counterparty, never free text, and «Нове завдання» prefills it from the КП (`getProductionQuoteDraft` returns `customer` when the КП is linked to a card). On save `CreateProductionOrder` copies the card's id and name into the order and, before the save, relinks the source КП to the same card and its name through Crm `IQuoteCustomerLinks` (`Adapters/Crm/ProductionQuoteLinker.cs`, `Features/Orders/Commands/CreateProductionOrder/OrderCustomers.cs`); the КП gets a history line «Клієнт із завдання в цех: … → …», its items, prices and quantities stay as they are, a refused link saves no order, and a cancelled form changes nothing (21.12.2026, Юлія's correction 63). Editing an existing order keeps its client name as it is.

## Code structure

```text
src/Modules/Production/
  Production.Domain/Production.Domain/Orders/
    ProductionOrder.cs           # aggregate: header, items, history lines, soft delete, version
    ProductionItem.cs            # item + ItemSource (snapshot from КП/Catalog) + ItemDetails (what people fill in)
    ProductionOrderChange.cs     # a line of «Історія змін»
    ItemApplication.cs, FabricPlan.cs, OrderText.cs, ProductionOrderEnums.cs
    ProductionStages.cs          # stage labels and order
    ModelCategory.cs             # «Категорія» of «Зведення за моделями», read from the model name
    ProductionShipment.cs, ProductionOrderFile.cs, ProductionTelegramDelivery.cs
  Production.Domain/Production.Domain/Settings/WorkshopSettings.cs   # «Налаштування цеху»: group, topic, on/off
  Production.Application/Production.Application/
    Abstractions/                # IProductionQuoteReader, IProductionFabricReader, IProductionStaffReader, IProductionModelReader,
                                 # IProductionFileStorage, IProductionTelegram, IProductionEmbroideryReader
    Features/Orders/
      Queries/                   # GetProductionOrders (sort, stage conveyor, attention), GetProductionOrderFilterOptions,
                                 # GetProductionModelSummary («Зведення за моделями»), GetProductionOrder, GetProductionOrderHistory,
                                 # GetProductionQuoteSources, GetProductionQuoteDraft (items with the extra fabrics of the model per variant: lining, insulation, fleece), GetQuotesWithOrders, GetProductionEmbroideries (picker, PRD-D41)
      Commands/                  # Create/Update/Copy/DeleteProductionOrder, ImportProductionOrders;
                                 # SetProductionItemStages, Create/Cancel/ConfirmProductionShipment, Close/Cancel/ReopenProductionOrder;
                                 # Upload/DeleteProductionOrderFile; SendProductionOrderTelegram («Надіслати в цех»);
                                 # ImportProductionProgress (stages, file links and Telegram marks of old orders),
                                 # ImportProductionReportPrices («Ціни КП» of old orders for «Звіти цеху»)
      Shared/
        Access/ProductionActor.cs  # who may create, edit, delete; which prices they see
        Validation/              # item details and application validators, shared rules
        OrderTracking.cs         # stages, shipments, status changes
        ProductionOrderFiltering.cs, OrderCards.cs (order + files + Telegram mark), QuoteItemResolver.cs
        Items/ItemDescriptions.cs  # «Опис» of an item (category, season, fabric properties, «Збережена комплектація»), read through the Catalog and Reference ports
        OrderMapping.cs, OrderNorms.cs, OrderNumbers.cs, OrderActors.cs, OrderMessages.cs, inputs and responses
    Features/Files/              # «Файли виробничих завдань»: Queries/GetProductionFiles (list, ProductionFileSearch: name words or task number),
                                 # Queries/GetProductionFileContent (PDF or picture bytes); Shared/ProductionFileTypes (image vs document, viewable types)
    Features/Settings/           # GetWorkshopSettings, UpdateWorkshopSettings, SendWorkshopTelegramTest; Shared/WorkshopSettingsReading
    Features/Passports/          # Queries/GetProductionOrderPassports, Queries/GetProductionItemPassport (PDF bytes);
                                 # Shared/ProductionPassports: the model by Catalog product or, for a moved item, by model code
  Production.Infrastructure/.../Persistence/Configurations/ProductionOrderConfiguration.cs, ProductionTrackingConfiguration.cs, JsonColumn.cs
  Production.Api/Production.Api/Endpoints/Orders/     # /api/production/orders: ProductionOrdersEndpoints (list, card, create…) and ProductionOrderTrackingEndpoints (stages, shipments, status, files, telegram, imports); one <UseCase>/ folder each
  Production.Api/Production.Api/Endpoints/Files/      # /api/production/files: ProductionFilesEndpoints (list, content); one <UseCase>/ folder each
  Production.Api/Production.Api/Endpoints/Passports/  # /api/production/orders/{id}/passports and …/items/{itemId}/passport (PRD-D73)
  Production.Api/Production.Api/Endpoints/Settings/   # /api/production/settings
src/Modules/Production/Production.Contracts/Production.Contracts/FabricPlans/  # IOrderFabricPlans for other modules; port IStockFacts that Warehouse implements (ADR-0019)
src/Modules/Production/Production.Infrastructure/Production.Infrastructure/Adapters/Crm/QuoteOrderLinks.cs  # Crm's IQuoteOrderLinks: which КП have an order
src/Modules/Production/Production.Infrastructure/Production.Infrastructure/Adapters/
  Crm/ProductionQuoteReader.cs       # Crm.Contracts IQuoteReader, sewn items and «Вишивка» rows
  Crm/ProductionQuoteLinker.cs       # Crm.Contracts IQuoteCustomerLinks: relink the source КП to the order's client card
  Crm/ProductionEmbroideryReader.cs  # Crm.Contracts IEmbroideryCalculationReader, without prices
  Catalog/ProductionModelReader.cs   # Catalog.Contracts ISewingModelReader, with the seamstress labour; IProductPassportReader
src/Modules/Production/Production.Infrastructure/Production.Infrastructure/Adapters/
  Reference/ProductionReferenceReaders.cs  # ProductionFabricReader over Reference.Contracts IFabricDirectory
  Identity/ProductionStaffReader.cs        # Identity.Contracts IStaffDirectory, by id and email
  Media/ProductionFileStorage.cs           # Media.Contracts ICdnStorage
  Reminders/ProductionTelegram.cs          # Reminders.Contracts ITelegramBot + the bot's groups
```

## Structure diagram

```mermaid
flowchart LR
  Admin[Brevi Admin «Виробничі завдання»] --> Endpoints[Production order endpoints]
  Endpoints --> UseCases[Order use cases]
  UseCases --> Db[(production.Orders / Items / OrderChanges)]
  UseCases --> Quotes[IProductionQuoteReader] -.host.-> Crm[Crm quotes]
  UseCases --> Models[IProductionModelReader] -.host.-> Catalog[Catalog sewing card]
  UseCases --> Fabrics[IProductionFabricReader] -.Reference.Contracts.-> Reference[Reference fabrics]
  UseCases --> Staff[IProductionStaffReader] -.Identity.Contracts.-> Identity[Identity users]
  UseCases --> Files[IProductionFileStorage] -.Media.Contracts.-> Media[Media CDN storage]
  UseCases --> Bot[IProductionTelegram] -.Reminders.Contracts.-> Reminders[Reminders bot and groups]
  UseCases --> Embroidery[IProductionEmbroideryReader] -.host.-> CrmEmb[Crm «Ціна вишивки»]
```

## Tests

- `tests/UnitTests/Production/Orders/ProductionOrderHandlerTests.cs` — create, idempotency, access, hidden prices, history, copy, delete, list filters, import (SQLite in memory, fake ports).
- `tests/UnitTests/Production/Orders/ProductionOrderFilterTests.cs` — filters, sort, stage conveyor and attention, model summary, filter options, category from the name.
- `tests/UnitTests/Production/Orders/ProductionTrackingHandlerTests.cs` — stages, shipments, close/cancel/reopen, files, Telegram once, settings, progress import, КП prices of old orders.
- `tests/UnitTests/Production/Orders/ProductionOrdersContractTests.cs` — DTOs and operations against the contract.
- `tests/UnitTests/Production/Passports/ProductionPassportTests.cs` — passports of the items, the PDF, a moved item by model code, contract.
- `tests/UnitTests/Production/Orders/ProductionFilesListTests.cs` — «Файли виробничих завдань»: list, search by name or task number, type, paging, content stream, validator, contract.
- `tests/IntegrationTests/Platform/Data/ProductionFilesPersistenceTests.cs` — the list in SQL over the trigram column and the access data migration on PostgreSQL (needs `BREVIERP_CATALOG_TEST_CONNECTION`).

Focused run: `dotnet test tests/UnitTests/UnitTests.csproj --filter FullyQualifiedName~UnitTests.Production`.

**Data:** [production schema](../../architecture/data-model/production.md)

## «Файли виробничих завдань» (menu group «Медіатека»)

Files are Production's own rows (`production.OrderFiles`), stored straight on the CDN through Media's `ICdnStorage`; they are not Media library rows. `GET /api/production/files` (`getProductionFiles`, page `production-files`, view only) lists the files of every task, the last added first, 50 a page (≤ 100): name, task block (`kind`), content type, size, `isImage`, `isViewable`, `isOldLink`, who added it and when, the task `orderId` and `orderNumber`, the item's `itemId`, `itemPosition` and `itemName`. `search` words match the file name (`OrderFiles.SearchText`, trigram index); a word like «Ц-00012», «ц12» or «12» also matches the task number. `type=image` keeps pictures, `type=document` the rest. Deleted files and files of deleted tasks are left out; adding and deleting stay in the task. `GET /api/production/files/{id}/content` (`getProductionFileContent`, `access:production-files|production-orders`, rate limit `Upload`) returns the bytes of a PDF or a JPEG/PNG/WebP/GIF picture for the Admin viewer; any other file, a deleted one or an old Google Drive link is 404 and opens by its link. Defaults: Admin, Manager, WorkshopChief view; a saved role that saw «Виробничі завдання» gets it through the Identity data migration `GrantMediaMenuPages` ([CAT-020, change 2026-12-09](../../specs/catalog/020-model-passports/README.md)).

## «Опис» of an item (order page and print form)

The model passport is read apart, for the print only: see PRD-D73 above.


Every item of the order card (`getProductionOrder` and every command that returns the card) carries `description`: `category` (read from the model name), `season` (kept on the item from the Catalog model when the order is made, else the model's current season; null when the model card has none, never a made-up value), `fabricComposition` and `fabricDensity` (from «Тканини» by the item's fabric code, null when not set), `compositionConfirmed` and `composition`, the rows of «Збережена комплектація»: `purpose` (Верх, Підкладка, Утеплювач, Фліс), `materialCode`, `materialName`, `color` (Верх only), `normPerItem` and `plan` (norm × quantity; the plan of «Верх» is the fabric plan by colour, the same as «Склад тканин» uses; both null for a «Верх» without a norm, which then shows the item's planned metres). The extra layers come from the Catalog «Комплектація» of the model and its fabric variant. `compositionConfirmed` is false when the Catalog model has no composition or the workshop has no norm: the form then shows «Склад збереженого КП не підтверджено». The sewing rate of an item comes from its fabric variant, or, when that variant has none, from the one rate every article of the model shares; with no rate it stays null and the form shows «Не вказано», never 0. «Нове завдання» (`getProductionQuoteDraft`) returns each item's `season` and `sewingRate` and `seesSewingRate`. Already on the card: `number` (the form shows `Ц-` and the number), `createdAt`, `managerName`, `shipments` of an item with dates; work records with dates are in `getProductionItemWork`. The model passport is not part of it.
