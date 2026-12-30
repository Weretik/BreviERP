# Modules

Every module has Api, Application, Contracts, Domain, and Infrastructure projects, and an optional `Mcp` project when it offers tools to AI clients (none does yet, [AI adapters](../../standards/module-rules.md#ai-adapters-inbound-and-outbound)); another module may use only its `Contracts` ([module rules](../../standards/module-rules.md)). Each section lists the module's aggregates: only a root carries `IAggregateRoot` and is written through a `DbSet` or repository, and its children change only through it ([DDD rules](../../standards/module-rules.md#domain-model-ddd)). The `Uses` and `offers` lines are what the `.csproj` references and `Contracts` projects hold today; `tools/docs/check_module_maps.py` fails CI when a module or project is missing here. How each link works is on the [C4 component diagram](../c4/README.md).

## ActivityLog

Layers: ActivityLog.Api, ActivityLog.Application, ActivityLog.Contracts, ActivityLog.Domain, ActivityLog.Infrastructure.

Aggregates (root → children): `ActivityEntry`.

Uses the `Contracts` of: —. `ActivityLog.Contracts` offers: `ActivityRecorded`, `IActivityDescriber`; it declares `IActivityActorNames`, which Identity implements ([ADR-0019](../decisions/0019-module-graph-without-cycles.md)).

Owns «Журнал дій» in schema `activity_log`: who created, changed or deleted what and when, for every staff member. It references no source module: Crm, Counterparties, Production, Warehouse, Catalog, Reference and Media raise domain events, describe them as `ActivityRecorded` of `ActivityLog.Contracts` and write them to their own outbox in the same save; ActivityLog's outbox handler stores each once. Staff names come from `Identity.Contracts`. Admin APIs live under `/api/activity-log` (`access:activity-log`, view only) ([ACT-001](../../specs/activity-log/001-staff-activity-log/README.md), [ADR-0016](../decisions/0016-domain-events-to-activity-log.md)).

## Identity

Layers: Identity.Api, Identity.Application, Identity.Contracts, Identity.Domain, Identity.Infrastructure.

Aggregates: `AccessToken` (personal access token of the admin CLI, CLI-001); users and roles are ASP.NET Identity tables.

Uses the `Contracts` of: ActivityLog, Media. `Identity.Contracts` offers: `IStaffDirectory`, `StaffRoles`. Implements ActivityLog's `IActivityActorNames`.

Owns users, roles, refresh sessions, authentication, and access policies. The `api/auth/session` routes for login, refresh, logout, and the current user are implemented. A request signs in with the session cookie or, from the admin CLI, with a personal access token `Bearer brv_…` (scheme `CookieOrAccessToken`, [ADR-0026](../decisions/0026-personal-access-tokens-for-the-cli.md)); tokens are made and revoked under `/api/profile/access-tokens`, and the director switches «Доступ через CLI» per person ([CLI-001](../../specs/identity/004-cli-access-tokens/README.md)).

## Catalog

Layers: Catalog.Api, Catalog.Application, Catalog.Contracts, Catalog.Domain, Catalog.Infrastructure.

Aggregates (root → children): `Product` → `ProductCategoryReference`, `ProductCharacteristicTable`, `ProductInformationBlock`, `ProductPhoto`, `SewingArticle`, `SewingMaterialLine`, `SewingOperationLine`; `ProductCategory`.

Uses the `Contracts` of: ActivityLog, Counterparties, Media, Reference. `Catalog.Contracts` offers: `ICatalogProductReader`, `IProductPassportReader`, `ISewingModelReader`, `ISewingPriceCalculator`. Implements Reference's `IPricingInputUsageSource`, `IPricingInputSubscriber`, `IPricingSettingsSubscriber` and Media's `IMediaFileUsageSource`.

Owns products and product categories. Product photos keep a Media library photo id and read URLs through `IProductMediaReader` (adapter over `Media.Contracts`); Catalog tells the library which products use a photo through the `IMediaFileUsageSource` port Media declares. A sewing model keeps the id of its PDF passport, a document of the same library ([CAT-020](../../specs/catalog/020-model-passports/README.md)), and offers it to other modules through `IProductPassportReader`.

## Reference

Layers: Reference.Api, Reference.Application, Reference.Contracts, Reference.Domain, Reference.Infrastructure.

Aggregates (root → children): `Fabric`; `FabricColor`; `GarmentAccessory`; `GarmentPart`; `GarmentPartOperation`; `PpeMarkupRule`; `PricingParameter`; `ProductSection`.

Uses the `Contracts` of: ActivityLog, Counterparties. `Reference.Contracts` offers: directories (`IFabricDirectory`, `IFabricColorDirectory`, `IPricingParameterDirectory` and others), `IPricingInputVersionReader`; it declares `IPricingInputUsageSource`, `IPricingInputSubscriber` and `IPricingSettingsSubscriber`, which Catalog implements. Implements Counterparties' `ISupplierUsageSource`.

Owns reference data for fabrics, accessories, garment parts, operations on parts, and additional reference data. Fabrics and accessories keep a supplier id of Counterparties (indexed, no foreign key); forms and sheet imports find suppliers through `ISupplierDirectory` and `ISupplierRegistry` ([CP-001](../../specs/counterparties/001-counterparties-module/README.md)).

## Accounting

Layers: Accounting.Api, Accounting.Application, Accounting.Contracts, Accounting.Domain, Accounting.Infrastructure.

Aggregates (root → children): `AuditEntry`; `BankStatement` → `BankStatementLine`; `FinanceAccount`; `FinanceAttachment`; `FinanceCategory`; `FinanceCounterparty`; `FinanceTransaction`; `FinanceTransfer`.

Uses the `Contracts` of: Counterparties. `Accounting.Contracts` offers: `IFinancePaymentReader`, `Expenses/IFinanceExpenseBook` (one expense per request id of another module, used by ManagerPayroll); it declares the port `Receivables/ICustomerDealTotals`, implemented by Deals ([REC-001](../../specs/accounting/002-customer-receivables-start/README.md)).

Owns «Бухгалтерія» in schema `accounting` with its own migration history: accounts and cash desks, income and expense categories and one change log (stage 1); operations, transfers, counterparties, attachments, bank import and reports follow by stage. Admin APIs live under `/api/accounting` for the Director only. Counterparties clients and suppliers are referenced by id without a database link ([ACC-001](../../specs/accounting/001-finance/README.md)).

## Counterparties

Layers: Counterparties.Api, Counterparties.Application, Counterparties.Contracts, Counterparties.Domain, Counterparties.Infrastructure.

Aggregates (root → children): `Customer` → `CustomerContact` → `CustomerChannel`, `CustomerExternalIdentity`, `CustomerNote`, `CustomerFile`; `Supplier`.

Uses the `Contracts` of: ActivityLog, Media (`ICdnStorage`, client files on the Brevi CDN; adapter `Infrastructure/Adapters/Media`). `Counterparties.Contracts` offers: `ILeadCustomerIntake` (similar cards for a lead, and the card that takes it), `ICustomerDirectory` (search, by KeepinCRM id, internal id by public id, the active client by public id or KeepinCRM id, the phone numbers of a client's contacts for Telephony), `ICustomerEmailDirectory` (the e-mails of a card, clients by e-mail, the current card of a merged one: Correspondence), `ICustomerLegalEntityDirectory` (a legal entity by id, clients by tax code: Deals, Shipping, Accounting), `ISupplierDirectory` (list, by name), `ISupplierRegistry` (supplier names of a sheet import); it declares `ICustomerUsageSource`, which Crm and Shipping implement, and `ISupplierUsageSource`, which Reference implements ([ADR-0019](../decisions/0019-module-graph-without-cycles.md)).

Owns «Контрагенти» in schema `counterparties` with its own migration history: clients with contacts, channels, external identities, notes, history, files («Файли», [CP-003](../../specs/counterparties/003-customer-files/README.md)), legal entities and alternative names ([CP-004](../../specs/counterparties/004-customer-legal-entities/README.md)) and the client mutation journal (`requestId` replay), suppliers, and both KeepinCRM syncs (`Integrations/KeepinCrm/{Clients,Suppliers}`, option section `KeepinCrm`). Admin APIs live under `/api/counterparties/customers` and `/api/counterparties/suppliers` (`access:counterparties`, group «Менеджер сервісу»); release 2 removed the old `/api/crm/customers` and `/api/reference/suppliers` aliases and the old tables. Client and supplier changes reach «Журнал дій» through its outbox ([CP-001](../../specs/counterparties/001-counterparties-module/README.md), [ADR-0023](../decisions/0023-counterparties-module.md)).

## Crm

Layers: Crm.Api, Crm.Application, Crm.Contracts, Crm.Domain, Crm.Infrastructure.

Aggregates (root → children): `EmbroiderySavedCalculation`; `EmbroiderySettings`; `Lead` → `LeadCall`; `LeadCallResult`; `LeadCategory`; `LeadSyncState`; `ManagerTask` → `ManagerTaskEvent`, `ManagerTaskStep`; `Quote` → `QuoteEvent`, `QuoteItem`; `QuoteIntroTemplate`; `QuoteSending`; `QuoteSettings`; `SiteRequest`; `StaffMailbox`.

Uses the `Contracts` of: ActivityLog, Catalog, Counterparties, Identity, Media, Reference, Reminders. `Crm.Contracts` offers: `IQuoteReader`, `IEmbroideryCalculationReader`, `ILeadEmailDirectory` (leads and their e-mails for Correspondence); it declares `IQuoteOrderLinks`, which Production implements. Implements Media's `IMediaFileUsageSource` and Counterparties' `ICustomerUsageSource`.

Crm is the «Менеджер сервісу» block: КП ([QTE-001](../../specs/crm/003-quotes/README.md)), embroidery prices, manager tasks, site requests, and leads with «Мій день» ([LEAD-001](../../specs/crm/006-leads/README.md)): one `Lead` aggregate whatever the source (AI sheet, KeepinCRM leads, the admin), with its own KeepinCRM lead source on the shared `KeepinCrm` section; deals («Угоди») are the separate module Deals. A КП, task or calculation keeps the client's ids (`QuoteCustomer`) and checks the client through its port `ICrmCustomerReader` over Counterparties' `ICustomerDirectory`. See the [feature map](../../features/crm/clients-and-quotes.md). A lead becomes a client card through `ILeadCustomerIntake` of Counterparties ([LEAD-003](../../specs/crm/010-lead-to-client/README.md)); Crm keeps only the link.

## Deals

Layers: Deals.Api, Deals.Application, Deals.Contracts, Deals.Domain, Deals.Infrastructure.

Aggregates (root → children): `Deal` → `DealLine`; `DealStage`.

Uses the `Contracts` of: Identity (`IStaffDirectory`, the active Managers and Admins a deal may be given to, adapter `Infrastructure/Adapters/Identity`); Counterparties (`ICustomerDirectory.FindByKeepinIdsAsync`, one batch per import, to link a deal to its client; `ICustomerDirectory.FindActiveAsync` for the client a new or edited deal picks; `ICustomerLegalEntityDirectory.FindAsync` for its legal entity; adapters `Infrastructure/Adapters/Counterparties`). Accounting (implements its port `Receivables/ICustomerDealTotals`: the deal sums of a client's «Взаєморозрахунки», adapter `Infrastructure/Adapters/Accounting`, [REC-001](../../specs/accounting/002-customer-receivables-start/README.md)). `Deals.Contracts` offers `Sales/IDealSalesReader` (the deals of a month by the rule of «Продажі за місяць», used by ManagerPayroll, [DEAL-004](../../specs/deals/004-deal-prepayment-month-sales/README.md)) and the port `Links/IDealLinkCounter`: a module that links records to a deal implements it, and «Видалити» warns about them ([DEAL-003](../../specs/deals/003-deal-retro-bonus-stages-staff-delete/README.md)); none implements it yet.

Owns «Угоди» in schema `deals`: what was sold or discussed with a client, its stage, funnel, responsible, total, result and lines, kept in Brevi after KeepinCRM is switched off. Made, edited and deleted in Brevi ([DEAL-002](../../specs/deals/002-deal-create-edit/README.md), [DEAL-003](../../specs/deals/003-deal-retro-bonus-stages-staff-delete/README.md): retro bonus, «Етапи угод», responsible employee, delete); also filled by the temporary import `POST /api/deals/keepincrm-import` (anti-corruption layer `Infrastructure/Integrations/KeepinCrm`, removable with the import). Admin APIs live under `/api/deals`, page `access:deals` ([DEAL-001](../../specs/deals/001-deals-from-keepincrm/README.md), [ADR-0022](../decisions/0022-deals-module.md)).

## Telephony

Layers: Telephony.Api, Telephony.Application, Telephony.Contracts, Telephony.Domain, Telephony.Infrastructure.

Aggregates (root → children): `Call`; `CallSync`; `InternalLine`.

Uses the `Contracts` of: Counterparties (`ICustomerDirectory.FindPhoneNumbersAsync`, the client's contact phones for the card tab; adapter `Infrastructure/Adapters/Counterparties`), Identity (`IStaffDirectory`, staff for internal numbers; adapter `Infrastructure/Adapters/Identity`). `Telephony.Contracts` offers nothing yet.

Owns «Дзвінки» in schema `telephony`: Binotel calls (webhook «API CALL COMPLETED» at `/api/telephony/binotel/webhook/{token}` and the background task «Дзвінки Binotel», which loads the history backward in 24-hour windows), internal numbers tied to managers, and the sync state. Binotel REST API behind `Infrastructure/Integrations/Binotel`; off without the secrets `binotel-key`, `binotel-secret`, `binotel-webhook-token`. Admin APIs live under `/api/telephony`, pages `access:calls` and `access:telephony-settings` ([TEL-001](../../specs/telephony/001-binotel-call-history/README.md), [ADR-0025](../decisions/0025-telephony-module.md)).

## Correspondence

Layers: Correspondence.Api, Correspondence.Application, Correspondence.Contracts, Correspondence.Domain, Correspondence.Infrastructure.

Aggregates (root → children): `Letter` → `LetterAddress`, `LetterAttachment`, `LetterCopy`; `Mailbox`.

Uses the `Contracts` of: Counterparties (`ICustomerEmailDirectory`, `ICustomerDirectory`: whose an e-mail is and which client a letter is attached to; adapter `Infrastructure/Adapters/Counterparties`), Crm (`ILeadEmailDirectory`; adapter `Infrastructure/Adapters/Crm`), Identity (`IStaffDirectory`, the name of a mailbox owner; adapter `Infrastructure/Adapters/Identity`), ActivityLog. `Correspondence.Contracts` offers nothing yet.

Owns «Листування» in schema `correspondence`: the managers' work Gmail connected for reading and their letters for two years back. The background task «Листування Gmail» reads them through `Infrastructure/Integrations/Gmail`; which card a letter is in is found at each read by its addresses, and only a person's choice is stored. Sending КП stays in Crm. Admin APIs live under `/api/correspondence`, pages `access:correspondence` and `access:unsorted-letters` ([MAIL-001](../../specs/correspondence/001-client-lead-letters/README.md), [ADR-0028](../decisions/0028-correspondence-module.md)).

## Shipping

Layers: Shipping.Api, Shipping.Application, Shipping.Contracts, Shipping.Domain, Shipping.Infrastructure.

Aggregates (root → children): `AddressBook` → `DeliveryAddress`; `Shipment`; `TrackingSync`.

Uses the `Contracts` of: Counterparties (`ICustomerDirectory.FindInternalIdAsync` and `FindActiveAsync`, the client of the card tab; `FindLinkKeysAsync`, merged cards; `ICustomerLegalEntityDirectory.FindAsync`, the receiving legal entity; adapter `Infrastructure/Adapters/Counterparties`), ActivityLog (`IActivityDescriber` of addresses and shipments). Implements the Counterparties port `ICustomerUsageSource` (clients with addresses or shipments). `Shipping.Contracts` offers nothing yet.

Owns «Відправки» in schema `shipping`: the client's delivery addresses (one default), Nova Poshta waybills with a copy of the address and their status, the last run of the background task «Статуси Нової пошти», and its outbox. Nova Poshta API 2.0 (read only) behind `Infrastructure/Integrations/NovaPoshta`; statuses are off without the secret `nova-poshta-api-key`. Admin APIs live under `/api/shipping`, pages `access:shipments` and `access:nova-poshta-settings` ([SHP-001](../../specs/shipping/001-customer-shipments/README.md), [ADR-0027](../decisions/0027-shipping-module.md)).

## ManagerPayroll

Layers: ManagerPayroll.Api, ManagerPayroll.Application, ManagerPayroll.Contracts, ManagerPayroll.Domain, ManagerPayroll.Infrastructure.

Aggregates (root → children): `PayrollMonth` → `ManagerSalary` → `SalaryPayout` → `PayoutDeal`; `PayrollRate`.

Uses the `Contracts` of: Deals (`IDealSalesReader`, the deals of a month and why one does not count), Identity (`IStaffDirectory`, employees with the role Manager), Accounting (`IFinanceExpenseBook`, the expense of a payout) from `Infrastructure/Adapters`, ActivityLog (`IActivityDescriber` of payouts, days and rates). `ManagerPayroll.Contracts` offers nothing yet.

Owns «Зарплата менеджерів» in schema `manager_payroll`: working days and days worked of a month, rates from a month on, payouts with a frozen copy of the deals, and its outbox, which writes or voids the expense in «Бухгалтерія». An unpaid salary is counted on read and stored nowhere. Admin APIs live under `/api/manager-payroll`, page `access:manager-payroll`, given to no role by default ([MPAY-001](../../specs/manager-payroll/001-manager-payroll/README.md), [ADR-0029](../decisions/0029-manager-payroll-module.md)). The workshop payroll stays in Production.

## Media

Layers: Media.Api, Media.Application, Media.Contracts, Media.Domain, Media.Infrastructure.

Aggregates (root → children): `MediaFile`; `MediaFolder`.

Uses the `Contracts` of: ActivityLog. `Media.Contracts` offers: `IMediaFileReader`, `IMediaFileUploader`, `IMediaUrlImporter`, `ICdnStorage`; it declares `IMediaFileUsageSource`, which Catalog and Crm implement.

Owns the photo library in schema `media`: folders, photos and PDF documents (model passports, [CAT-020](../../specs/catalog/020-model-passports/README.md)) on the Brevi CDN (adm.tools adapter in Infrastructure; PdfPig counts pages). Admin APIs live under `/api/media` for Manager and Admin (page `media`); document reads also for page `model-passports` (menu group «Медіатека»). `ICdnStorage` lets other modules store, delete and read back raw CDN files (Production task files, site request files, avatars). Other modules store only the photo id ([MED-001](../../specs/media/001-media-library/README.md)).

## Production

Layers: Production.Api, Production.Application, Production.Contracts, Production.Domain, Production.Infrastructure.

Aggregates (root → children): `ForecastQueue`; `ModelFabricNorm`; `PayrollAdjustment`; `PayrollIssued`; `PayrollMonth`; `PayrollPayment`; `PayrollRole`; `ProductionOrder` → `ProductionItem`, `ProductionOrderChange`, `ProductionOrderFile`, `ProductionShipment`; `ProductionTelegramDelivery`; `ProductionWork`; `WorkshopArchiveRecord`; `WorkshopEmployee`; `WorkshopSettings`; `WorkshopTimeChange`; `WorkshopTimeEntry`.

Uses the `Contracts` of: ActivityLog, Catalog, Counterparties, Crm, Identity, Media, Reference, Reminders. `Production.Contracts` offers: `IOrderFabricPlans`; it declares `IStockFacts`, which Warehouse implements. Implements Crm's `IQuoteOrderLinks`.

Owns the sewing workshop «Швейний цех» in schema `production`: workers (no sign-in), fabric norms per Catalog model code, orders, work log, payroll and reports. The fabric stock moved to the Warehouse module; Production gives it the plan of items by colour and reads issues and balances for «Звіти цеху» through its port `IProductionStockReader` over `Warehouse.Contracts`. Admin APIs live under `/api/production` for WorkshopChief and Admin. Catalog models and payroll coefficients from «Параметри ціноутворення» are read through ports adapted over `Catalog.Contracts` and `Reference.Contracts` ([PRD-001](../../specs/production/001-workshop-references/README.md)).

## Warehouse

Layers: Warehouse.Api, Warehouse.Application, Warehouse.Contracts, Warehouse.Domain, Warehouse.Infrastructure.

Aggregates (root → children): `FabricIssue` → `FabricIssueLine`; `FabricItemPlan` → `FabricItemPlanPart`; `FabricStock` (creates its `FabricMovement` records); `FabricMovement`; `FabricMovementRevision`; `StockOperation`; `StockTransfer`.

Uses the `Contracts` of: ActivityLog, Counterparties, Identity, Production, Reference. `Warehouse.Contracts` offers: nothing yet. Implements Production's `IStockFacts`.

Owns «Склад тканин» in schema `warehouse`: stock lines by fabric and colour, their movements and the «Видача» packages to order items. Admin APIs live under `/api/warehouse` (policies `access:fabric-stock`, and `access:production-orders` for the «Тканина» tab of an order item). Orders, items and their fabric plan stay in Production, fabrics, suppliers and colours in Reference; Warehouse keeps their ids as values and reads them through ports adapted over `Production.Contracts` and `Reference.Contracts` ([WH-001](../../specs/warehouse/001-warehouse-module/README.md)).

## Ai

Layers: Ai.Api, Ai.Application, Ai.Contracts, Ai.Domain, Ai.Infrastructure.

Aggregates (root → children): `AiPrompt`; `AiSettings`; `AiUsageMonth`.

Uses the `Contracts` of: —. `Ai.Contracts` offers: `IStructuredDataExtractor`, `IAiBasePrompt`.

Owns «Налаштування ШІ» in schema `ai`: the OpenAI key (encrypted with ASP.NET Data Protection, never returned), fast and strong models with their prices, on/off, the monthly limit and use, and the admin's extra rules per request kind. Admin APIs live under `/api/ai` (Admin). Other modules call it only through `Ai.Contracts` (`IStructuredDataExtractor`), implemented over `ExtractStructuredDataCommand` ([AI-001](../../specs/ai/001-ai-settings/README.md)).

## Purchasing

Layers: Purchasing.Api, Purchasing.Application, Purchasing.Contracts, Purchasing.Domain, Purchasing.Infrastructure.

Aggregates (root → children): `PurchaseCheckedDocument`; `PurchaseCheckedDocumentHistory`; `PurchaseMessage` → `PurchasePayment`; `PurchaseMessageFile`; `PurchaseRecognitionAttempt`; `PurchaseReviewChange`; `PurchaseSourceRevision`; `PurchaseSourceRow`; `PurchaseSyncState`.

Uses the `Contracts` of: Accounting, Ai, Counterparties, Scheduling. `Purchasing.Contracts` offers: nothing yet.

Owns the purchase invoice register «Рахунки на закупку» in schema `purchasing`: Telegram messages read from the Google Sheet «финансы», their sheet rows, raw history, document links, the manual supplier link and note, and the checked facts of each original (read by the Ai module or uploaded by hand). Admin APIs live under `/api/purchasing` for the Director only. Suppliers are referenced by Reference supplier id without a database link ([PUR-001](../../specs/purchasing/001-purchase-invoices/README.md)).

## Content

Layers: Content.Api, Content.Application, Content.Contracts, Content.Domain, Content.Infrastructure.

Aggregates (root → children): `Article` → `ArticleText`; `ProductPage` → `ProductPageText`; `SiteCategory` → `SiteCategoryText`; `SiteCategoryProduct`; `SiteCompanyInfo`; `SiteGallery`; `SitePage`; `SiteRedirect`; `SiteSeoSettings`.

Uses the `Contracts` of: Catalog, Media, Reference. `Content.Contracts` offers: nothing yet.

Owns what the public site says about a product in schema `content`: the «Показувати на сайті» mark, the page address and texts in Ukrainian and Russian (name, SEO, short facts, description, characteristics). It also owns the category tree of the site (categories and subcategories with their mark, address, order, SEO and text, and which products each holds) ([CNT-003](../../specs/content/003-site-categories/README.md)). Admin APIs live under `/api/content` (policies `access:content-products`, `access:content-categories` and `access:content-articles`). It also owns the articles of the site with their SEO; their pictures are photos of the Media library named by id and read through its port `IContentMediaReader` over `Media.Contracts` ([CNT-004](../../specs/content/004-articles/README.md)). The product itself, its section, fabrics, prices and photos stay in Catalog, Reference and Media; Content keeps only the Catalog product id without a database link and reads the rest through its port `IContentCatalogReader`, adapted over `Catalog.Contracts` and `Reference.Contracts` ([CNT-002](../../specs/content/002-product-pages/README.md)).

## Reminders

Layers: Reminders.Api, Reminders.Application, Reminders.Contracts, Reminders.Domain, Reminders.Infrastructure.

Aggregates (root → children): `NonWorkingDay`; `ReminderChat`; `ReminderOccurrence` → `ReminderAction`; `ReminderTask`; `SentReminderMessage`.

Uses the `Contracts` of: —. `Reminders.Contracts` offers: `ITelegramBot`, `TelegramGroup`.

Owns deadline reminder tasks, their periods and action history, Telegram chats and extra non-working days in schema `reminders`. Admin APIs live under `/api/reminders`; the Telegram webhook is in the same module, and the daily send runs as the `Host.Seed --reminders-dispatch=true` mode. See the [feature map](../../features/reminders/telegram-reminders.md).

## Scheduling

Layers: Scheduling.Api, Scheduling.Application, Scheduling.Contracts, Scheduling.Domain, Scheduling.Infrastructure.

Aggregates (root → children): `ScheduledTask`; `ScheduledTaskRun`.

Uses the `Contracts` of: —. `Scheduling.Contracts` offers: `IBackgroundTaskRequests` (start a «Фонові задачі» task, used by Purchasing for `purchase-recognition`).

Owns the background tasks «Фонові задачі» in schema `scheduling`: the code list of tasks, their schedules in Kyiv time, the scheduler tick that sends the outbox and starts the `brevierp-tasks` job for due tasks, the run history and «Запустити зараз». Admin APIs live under `/api/scheduling` ([SCH-001](../../specs/scheduling/001-background-tasks/README.md)).

## Shared BuildingBlocks

Shared domain primitives, Application behaviors, domain event and result handling, and technical adapters.
