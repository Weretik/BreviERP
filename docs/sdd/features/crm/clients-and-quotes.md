# «Менеджер сервісу»: clients and КП

**Implemented:** КП (commercial proposals) stages 1–6: create, edit «Товари та ціни», reprice, give to a manager, «Налаштування КП», the PDF, sending from each staff member's own Gmail, «КП для знайомства» with «Готові шаблони», «Виріб з нуля», «Змінити склад», history, copy, delete (Director) and the transfer of old Calculator КП; «Архів» was removed on 2026-11-08. The earlier Codex quote, custom sewing, PDF, email and archive work was removed on 2026-11-04.

Clients (customers, contacts, KeepinCRM client sync) moved to the Counterparties module on 2026-12-09 ([CP-001](../../specs/counterparties/001-counterparties-module/README.md)); see the [clients card](../counterparties/customers.md). Crm reads them only through `Counterparties.Contracts` `ICustomerDirectory` and keeps the client reference on a КП, task or lead.

## КП (commercial proposals)

[QTE-001](../../specs/crm/003-quotes/README.md), [API contract](../../contracts/openapi.json), tables `Quotes`, `QuoteItems`, `QuoteItemOptions`, `QuoteItemOptionFabrics`, `QuoteSettings`, `StaffMailboxes`, `QuoteSendings`, `QuoteIntroTemplates`, `QuoteEvents` in [schema crm](../../architecture/data-model/crm.md).

- «КП за місяць» of «Робочий стіл» ([DESK-001](../../specs/identity/003-role-desks/README.md)): `GET /api/crm/quotes/period` counts КП created and sent in a Kyiv period, in total and per responsible person (code `Quotes/Period/`, test `QuotePeriodTests`).
- Any Manager creates a КП and becomes responsible; a Manager sees and changes only own КП. Admin (the Director also holds Admin) sees all and gives a КП to any active manager (`PUT /api/crm/quotes/{id}/responsible`).
- Number «n-month-year» (`37-9-2026`), counted per Kyiv month; a parallel create retries with the next number.
- Items: sewing model with fabric variants, catalog PPE, one-off PPE. Each row has three prices (до 9 / 10–40 / від 41 шт.) with a «show» flag; at least one shown price must be above zero.
- Embroidery and print typed in the КП (R-37–R-39): a «Вишивка» or «Нанесення» item (`Decoration`: the price of one piece only, no quantity and no sum, value object `QuoteDecorationRow`), or embroidery and print included in a product price (`QuoteIncludedDecoration`: the cost of one piece added to every client price, a bold line «У ціну виробу включена …» under the name in the PDF). The PDF never shows the internal item kind, only season and code. Code: `Quotes/Items/`, `Shared/Building/QuoteDecorationItems.cs`, `Shared/Pdf/QuotePdfDecoration.cs`; tests `UnitTests/Crm/Quotes/Decorations/`.
- A new Catalog row takes texts and published prices from the Catalog; a saved row keeps them, so a save never reprices. Sewing prices are never typed by hand. A PPE price that differs from the Catalog needs a reason and records who and when. One-off PPE prices are manual. A one-off PPE also has «Постачальник»: a name picked from the suppliers or typed (`SupplierName`, up to 200 characters, manager only, never in the PDF), next to the supplier link.
- «Перерахувати за актуальними цінами» (`POST …/reprice`) first lists changes, then applies them; manual prices stay; rows the Catalog cannot price are listed and keep their prices.
- `Version` is checked on every write; a stale save gets 409 «КП змінили в іншому вікні».
- «Налаштування КП» (`GET`/`PUT /api/crm/quote-settings`, Admin role): requisites and logo, each staff member's КП contact, letter template, PDF texts (7 opening texts by the КП composition and the small PDF labels, R-35), introduction catalogue texts with five «Переваги», letter variants. Before the first save the old Calculator values are returned with version 0.
- «Сформувати КП» (`GET /api/crm/quotes/{id}/pdf`): PDF of the saved КП, drawn on request by QuestPDF with embedded Noto Sans; only shown items and prices (as tiles in whole hryvnias rounded up, hidden quantities leave no gap; a position is never split between pages), the opening text that fits the composition, client comment, the responsible manager's contact (saved one, else the account's) and requisites; every fixed text comes from the settings (R-35). Code: `Crm.Infrastructure/Integrations/Pdf/`.
- Gmail (R-15): `POST /api/crm/mailboxes/{userId}/connect` gives the Google consent address (send permission only), the anonymous `google-callback` stores the address and the encrypted refresh token in `crm.StaffMailboxes`; `GET /api/crm/quotes/{id}/send-draft` gives the letters with marks filled, `POST /api/crm/quotes/{id}/send` sends the PDF from the sender's own Gmail, logs `crm.QuoteSendings` and marks the КП Sent. Setup: [Gmail for КП](../../operations/configuration/crm-gmail.md).
- Manager fabric line (R-31): `GET /api/crm/quote-lookups/fabrics?ids=` gives composition, density, price per metre and supplier (id, name) of Reference fabrics for the line under each КП fabric; not in the PDF. Code: `Quotes/FabricFacts/`, adapter `Crm.Infrastructure/Adapters/Reference/QuoteFabricFactsReader.cs`; test `QuoteFabricFactsTests`.
- «КП для знайомства» (R-16–R-18): `POST`/`PUT /api/crm/quote-introductions` save a КП of kind Introduction with a layout (summer and winter pages, or one) of 4 models each: the main model of the season first (codes in «Налаштування КП», defaults MOD-166 «Імпульс» and MOD-169 «Прайм»), then 3 models of that season, one fabric each. The server turns them into ordinary sewing items with only the від 41 шт. price shown, so saved prices stay. `GET /api/crm/quote-lookups/introduction` gives the main models and letter names, `searchCrmQuoteCatalog` takes `season`, `GET /api/crm/quote-lookups/products?ids=` reloads chosen models. The PDF of an introduction (`QuoteIntroPdfDocument`) follows the client's sample: one page per season with the banner and main model, «Переваги», three model cards, the prices note, next step and contacts; built-in banners and Roboto are embedded resources. The setup gives each letter's subject and text; a subject or text changed in the editor is kept on the КП (`letterSubject`, `letterBody`) and the send draft puts the chosen letter first with it and fills «Кому».
- «Готові шаблони» (R-19): `GET`/`POST /api/crm/quote-intro-templates`, `DELETE …/{id}`; shared by all staff, unique name, no prices; the author, Director or Admin delete.
- «Виріб з нуля» (R-20): an item of kind CustomSewing has no Catalog product: the manager names it and picks accessories and operations (shared) and one or more variants, each a sum of fabrics with metres (R-26). `POST /api/crm/quote-lookups/custom-sewing-price` prices each variant through the Catalog query `CalculateSewingCompositionQuery` (the same formula, settings and reference versions as a Catalog article; nothing saved) and returns line names, minutes, labour and the three prices or the problems. Saving prices it the same way; while its composition and fabrics stay, a save keeps the prices, and «Перерахувати» prices it again from the saved composition. Lines are in `crm.QuoteItemLines`, variant fabrics in `crm.QuoteItemOptionFabrics`. Each variant also keeps the full cost of one product from the same calculation (`FullCost`, R-36, manager only, never in the PDF); a save without changes, «Копіювати» and «Перерахувати» carry it with the prices.
- Model in another fabric (R-27): a Sewing row with `articleId` null and one Reference fabric is priced the same way from the model's shared lines (`IQuoteModelCompositionReader`) in `QuoteItemsBuilder`; «Перерахувати» repeats it.
- «Змінити склад» (R-21): `GET /api/crm/quote-lookups/catalog/{productId}/composition` returns a sewing model's Catalog composition (variant fabrics with metres, shared accessories, extra fabrics, services and operations) through `IQuoteModelCompositionReader`. The changed item is a CustomSewing that keeps the model's `ProductId`, code, link and season; services are lines of kind `Service` with the other-cost code, extra fabrics lines of kind `Fabric`.
- «Історія змін» (R-22): `GET /api/crm/quotes/{id}/history` lists `crm.QuoteEvents` newest first: created or copied, saved, sent, repriced, given to a manager (and archived or restored before R-23 removed the archive), with who and when. Handlers add the line in the same save as the change. A new production order relinks its source КП to the order's client card and name (`Quote.LinkCustomer`, line «Клієнт із завдання в цех: … → …»; items and prices unchanged).
- «Архів» removed (R-23): КП archived before are not listed; the Director sees their count (`GET /api/crm/quotes/legacy-archive`) and deletes them (`DELETE …/legacy-archive`); a КП kept by a production order returns to the list. Code: `Quotes/LegacyArchive/`.
- «Видалити КП» (R-33): Director only, any status; a КП with a production order is 409. Code: `Quotes/DeleteQuote/`, `Quotes/ProductionLinks/`, host `Crm/QuoteProductionOrders.cs`.
- Own item photo (R-34): `POST /api/crm/quote-lookups/photos` stores the photo in the media folder «Фото КП» and returns its address. Code: `Quotes/Photos/`, adapter `Crm.Infrastructure/Adapters/Media/QuotePhotoStorage.cs`; test `QuoteLifecycleTests`.
- A КП stores the client picked in «Кому» as `QuoteCustomer` (internal id and public id together); the API takes and returns `customerPublicId` ([CARD-001](../../specs/crm/008-counterparty-cards/README.md)).
- Client card tab «КП»: `getCrmQuotes?customerPublicId=&from=&to=` lists that client's КП created in the period, within the actor's access (a Manager sees only own). Tasks (`getCrmTasks?filter=All&customerPublicId=`) and saved «Ціна вишивки» calculations (`getCrmEmbroideryCalculations?customerPublicId=`) take the same client and period.
- `ICustomerDirectory.FindInternalIdAsync` (Counterparties.Contracts) gives another module the internal id of a client by its public id (Production uses it for the card's «Завдання в цех»).
- «Копіювати» (R-24): `POST /api/crm/quotes/{id}/copy` makes a new draft with the next number and the same items and saved prices (`Quote.CopyAs`); the actor becomes author and responsible.
- Transfer of old Calculator КП (R-25): `POST /api/crm/quote-import` (Admin) with `dryRun`; keeps numbers, people, dates, status, saved prices and history, links items to the Catalog by code, skips КП transferred before. Runbook: [old КП transfer](../../operations/data/migrations-and-seeding.md#old-кп-transfer).

```text
src/Modules/Crm/
  Crm.Domain/Crm.Domain/Quotes/          Quote (with QuoteIntroduction, copy, the old archive mark), QuoteEvent (history), QuoteItem, QuoteItemOption, QuotePrice, QuoteNumber, limits
    Introductions/                       QuoteIntroTemplate («Готовий шаблон») and its limits
    Settings/                            QuoteSettings (one row), its sections, defaults from the Calculator
    Sending/                             StaffMailbox (connected Gmail), QuoteSending (sent letter), limits
  Crm.Application/Crm.Application/Abstractions/Quotes/  ports implemented by Crm.Infrastructure: IQuoteStore (CrmDbContext), IQuoteCatalogReader,
                                       IQuoteStaffReader, IQuoteSewingCalculator, IQuoteModelCompositionReader, IQuoteProductionOrders,
                                       IQuotePdfRenderer, IGmailClient, IMailboxProtector, IQuoteImportLookup, IQuotePhotoStorage, IQuoteFabricFactsReader
  Crm.Application/Crm.Application/Features/Quotes/
    Commands/                          CreateQuote SaveQuote DeleteQuote CopyQuote SetQuoteResponsible RepriceQuote UploadQuotePhoto LinkQuoteCustomer (Production through Crm.Contracts IQuoteCustomerLinks)
                                       ImportQuotes (transfer of Calculator КП: validator, handler, mapper, report) PurgeLegacyArchivedQuotes
                                       CreateQuoteIntroduction SaveQuoteIntroduction CreateQuoteIntroTemplate DeleteQuoteIntroTemplate
                                       SaveQuoteSettings StartMailboxConnect CompleteMailboxConnect DisconnectMailbox SendQuote AddEmbroideryToQuote
    Queries/                           GetQuote GetQuotes GetQuoteHistory GetLegacyArchivedQuotes GetQuotePeriod GetQuoteStaff
                                       SearchQuoteCatalog GetQuoteCatalogProducts GetQuoteModelComposition CalculateQuoteCustomSewing («Виріб з нуля»)
                                       GetQuoteFabricFacts GetQuoteIntroductionSetup GetQuoteIntroTemplates GetQuoteSettings GetQuotePdf GetQuoteSendDraft
    Shared/Access/                     QuoteActor (own vs all), messages, actor name lookup
    Shared/Validation/                 FluentValidation of the editor content
    Shared/Building/                   QuoteItemsBuilder (Catalog prices, manual price audit), QuoteDecorationItems, QuoteNumbering, Kyiv clock
    Shared/Introductions/              Validation/, Building/ (pages → items, page rules), Templates/
    Shared/Settings/                   DTOs, mapper, Reading/
    Shared/Pdf/                        QuotePdfModel (client view) and builder, Composing/ (shared PDF build), Introduction/ (catalogue client view)
    Shared/Sending/                    Gmail options, recipients, marks
    Shared/                            inputs, responses, Mapping/, custom sewing item builder
  Crm.Infrastructure/Crm.Infrastructure/
    Persistence/Configurations/Quotes/   EF mappings of КП, settings, mailboxes and sendings
    Persistence/Repositories/QuoteStoreErrors.cs  unique-number, settings and mailbox race detection
    Integrations/Pdf/                    QuestPDF documents (КП, introduction catalogue), shared parts, renderer, photo loader, fonts
    Integrations/Gmail/                  GmailClient (OAuth + upload send), MIME letter, Data Protection token store, options
  Crm.Api/Crm.Api/Endpoints/Quotes/      groups Quotes, QuoteIntroductions, QuoteIntroTemplates, QuoteLookups, QuoteSettings,
                                         Mailboxes, QuoteImport; <UseCase>/ folder per use case with its request
  Crm.Api/Crm.Api/Endpoints/Mailboxes/   MailboxesEndpoints.cs: group /api/crm/mailboxes (ConnectCrmMailbox, CrmMailboxGoogleCallback, DisconnectCrmMailbox; Gmail for КП)
src/Modules/Crm/Crm.Contracts/Crm.Contracts/{Quotes,Embroidery}/  IQuoteReader, IEmbroideryCalculationReader for other modules; port IQuoteOrderLinks that Production implements (ADR-0019)
src/Modules/Crm/Crm.Infrastructure/Crm.Infrastructure/Contracts/          their implementations (Mediator queries)
src/Modules/Crm/Crm.Infrastructure/Crm.Infrastructure/Adapters/Catalog/
  QuoteCatalogReader.cs                  Catalog.Contracts ICatalogProductReader + Reference.Contracts fabrics
  QuoteSewingCalculator.cs               «Виріб з нуля» through Catalog.Contracts ISewingPriceCalculator, names from Reference.Contracts
  QuoteModelCompositionReader.cs         model composition for «Змінити склад» through Catalog.Contracts ISewingModelReader
  QuoteImportLookup.cs                   Catalog products and Reference rows by code for the old КП transfer
src/Modules/Crm/Crm.Infrastructure/Crm.Infrastructure/Contracts/Quotes/QuoteProductionOrders.cs  orders linked to КП (every IQuoteOrderLinks: Production)
src/Modules/Crm/Crm.Infrastructure/Crm.Infrastructure/Adapters/Identity/QuoteStaffReader.cs  active Manager/Admin users (Identity.Contracts)
```

## Tests

- КП rules, builder, settings validation, sending (recipients, MIME letter, consent address, ID token), PDF (client view, render smoke; `BREVI_QUOTE_PDF_OUT=<file>` saves the sample) and introductions (page rules, catalogue view; `BREVI_QUOTE_INTRO_PDF_OUT=<file>`), «Виріб з нуля» (`QuoteCustomSewingTests`; old КП transfer `QuoteImportTests`; Catalog formula in `SewingCompositionPricingTests`): `dotnet test tests/UnitTests/UnitTests.csproj --filter FullyQualifiedName~UnitTests.Crm.Quotes`.
- КП on PostgreSQL (numbers, own vs all, stale version, reprice, responsible, delete (Director, production order), history, old archive purge, copy; settings save and PDF source; Gmail connect, send, failure and send draft with fakes; introductions and templates; «Виріб з нуля» save and reprice; old КП transfer dry run, run, rerun and taken numbers): `dotnet test tests/IntegrationTests/IntegrationTests.csproj --filter FullyQualifiedName~IntegrationTests.Crm.Quote` with `BREVIERP_CRM_TEST_CONNECTION` pointing at a local PostgreSQL.
- Clients and the KeepinCRM client sync: see the [clients card](../counterparties/customers.md#tests).
