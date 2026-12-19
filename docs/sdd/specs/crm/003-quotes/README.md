# QTE-001 — «КП»: commercial proposals

**Status:** stages 1–6 implemented 2026-11-04. **Date:** 2026-11-03 (idea), 2026-11-04 (specification, stage 1). **Module:** Crm («Менеджер сервісу»: clients, КП, later leads, deals and tasks), schema `crm`, migration history `crm.__EFMigrationsHistory` ([module rules](../../../standards/module-rules.md)). Feature card: [clients and КП](../../../features/crm/clients-and-quotes.md).

## Why

Managers build commercial proposals (КП) in the client's old Calculator cabinet. Brevi now holds everything a КП is built from: products with fabric variants and three published prices, PPE with live prices, short «для КП» descriptions of products and fabrics, current site links, photos and clients from KeepinCRM. The product owner asked on 2026-11-04 for the first working ways to create a КП in the Admin, with the screens and rules of the old cabinet (owner's screenshots and answers in the project thread «Сделать создание КП в Brevi»).

## Decision: new КП inside Crm, the earlier Crm quotes removed

Crm contained versioned quotes, introductions, issuer settings, PDF, Gmail delivery and archive tooling built by Codex during the earlier port ([CRM-001](../001-clients-quotes-custom-sewing/README.md), history only). It was written against the old catalogue, was never used by staff, and was about 700 files of journals and idempotency stores that a КП does not need.

The owner decided on 2026-11-04: delete all of that work, keep the clients from KeepinCRM, and build the new КП in the Crm module, which is the whole «Менеджер сервісу» block (КП now; leads, deals and tasks later), with its own schema and clean architecture. Migration `RemoveCodexQuoteTables` drops the old tables and their trigger functions (their test data is not kept); `AddQuotes` creates the new ones.

## Kinds of КП

| Kind | What the manager does | Prices shown |
| --- | --- | --- |
| **Під запит** (request) | Picks a client, adds products: sewing model with one or more fabric variants, catalogue PPE, one-off PPE; later a model from scratch | Up to three per variant: до 9 шт., 10–40 шт., від 41 шт.; each can be hidden |
| **Для знайомства** (introduction) | Picks a layout (general = summer + winter page, summer, winter), three more models per page and one fabric per model, a recipient and a letter text | Only від 41 шт. |

## Rules

### Stage 1 — creating a КП «під запит»

- **R-01:** Any Manager, Director or Admin creates a КП. Its author and responsible person are the creator. A Manager sees and changes only КП where they are responsible; Director and Admin see and change all.
- **R-02:** Director and Admin can make any active staff member (Manager, Director, Admin) responsible for a КП, including themselves. The author never changes.
- **R-03:** The number is assigned on the first save as `<n>-<month>-<year>` (Kyiv date), where `n` counts КП of that month from 1. It never changes.
- **R-04:** A КП has an internal name of the client or request (required, up to 200 characters, only staff see it), an optional KeepinCRM client from Crm, an optional recipient name and company name (up to 200), a comment for the client and an internal manager note (up to 4000 each).
- **R-05:** Items keep their order. Item kinds: sewing model, catalogue PPE, one-off PPE. A sewing model or catalogue PPE must be active in Catalog when added.
- **R-06:** An item copies its name, «для КП» description, site link, photo and season from Catalog when added. The description is editable inside the КП only (up to 4000); Catalog does not change.
- **R-07:** A sewing item has one or more fabric variants, each an active variant (Article) of that model, without repeats. A variant copies the fabric name, composition, density, the fabric «для КП» description and the three published prices. A variant without a published price cannot be added; the message names the reason. One variant may be marked «Рекомендований варіант».
- **R-08:** A catalogue PPE item has one price row with the three current prices. The manager may replace any of them with a manual positive price and a reason (up to 500); the КП keeps the source price, the manual price, the reason, who and when.
- **R-09:** A one-off PPE item has a name (required), description, optional supplier link and three manual prices; at least one price must be positive. It does not create a product.
- **R-10:** Each of the three prices of a variant or PPE row has a «show in КП» flag. A saved КП must show at least one positive price per item.
- **R-11:** Prices copied into a КП never change by themselves. «Перерахувати за актуальними цінами» reloads the current Catalog prices of all catalogue items, keeps manual PPE prices, and lists what changed (old → new) and what is no longer available.
- **R-12:** A КП is a draft until it is sent (stage 3). Every save checks the version the editor loaded; a stale save is rejected with 409 and the editor offers to reload.

### Stage 2 — settings and PDF

- **R-13:** «Налаштування КП» is visible only to Director and Admin: company requisites (name, ЄДРПОУ, ІПН, IBAN, address, phone, email, site, logo), the contact each staff member shows in a КП (name, phone, email), the email subject and text with marks `{quoteNumber}`, `{managerName}`, `{managerPhone}`, `{managerEmail}`, `{site}`, PDF texts (title, VAT note, call-to-action), the introduction catalogue texts with five «Переваги», and the introduction letter variants.
- **R-14:** «Сформувати КП» saves the КП and produces a PDF from saved data only: shown items, variants and prices, the client texts, the responsible person's contact and the requisites. Internal names, notes, costs, suppliers, manual price reasons and hidden prices never appear in it.

Stage 2 design: one `crm.QuoteSettings` row (sections as jsonb, `Version` concurrency token); before the first save the API returns the old Calculator values (`QuoteSettingsDefaults`). A staff member without a saved contact shows their account name, phone and email. The PDF is drawn on request by QuestPDF (Community license) with embedded Noto Sans (`GET /api/crm/quotes/{id}/pdf`), nothing is stored; photos and the logo are read from their https links, a broken link is left out. The intro texts and letter variants are stored now and used in stage 4.

### Stage 3 — sending by Gmail

- **R-15:** Each manager sends from their own Gmail address, connected once in «Налаштування КП» (the Director presses «Підключити» for a manager, the manager grants Google send access once; the Google OAuth app the owner already created for the earlier single sender is reused). Sending shows the recipient, subject and text (editable), attaches the PDF of the saved КП and on success marks the КП sent with the date. A failure leaves it a draft and shows the reason.

Stage 3 design: Google OAuth web client with `openid email gmail.send` only (no reading of mail). «Підключити Gmail» (`POST /api/crm/mailboxes/{userId}/connect`, the Director or Admin for anyone, a manager for themselves) returns the consent address with a signed 15-minute state; Google calls `GET /api/crm/mailboxes/google-callback`, which stores the verified address and the refresh token encrypted by Data Protection in `crm.StaffMailboxes` and redirects to the Admin. A manager sends from their own connected Gmail, not the responsible person's: `GET …/send-draft` gives the letters (template first, then variants) with marks filled from the sender's КП contact; `POST …/send` with the shown version builds the PDF exactly as R-14, sends it through the Gmail upload endpoint and only then records `crm.QuoteSendings`, sets Sent and `LastSentAt`. A sent КП can be edited and sent again; only drafts can be deleted. Without the Google client id and secret Gmail is off and both actions say so ([setup](../../../operations/configuration/crm-gmail.md)). An empty saved phone or email of a КП contact now falls back to the account.

### Stage 4 — introduction КП

- **R-16:** «КП для знайомства» is a КП of kind Introduction with a layout: «Загальне» (page «Літній спецодяг» and page «Зимовий спецодяг»), «Літній» or «Зимовий» (one page). Each page starts with the fixed main model of its season («Імпульс» for summer, «Прайм» for winter; their product codes are set in «Налаштування КП», defaults `MOD-166` and `MOD-169`) and has three more distinct active sewing models of that season (Catalog season «Літо» or «Зима»). Every model shows one fabric variant with its published від 41 шт. price; the other prices are hidden and nothing is typed by hand.
- **R-17:** The introduction has an internal name (as R-04), a recipient email (optional on save, up to 320), an optional contact person and company name, an internal note and the chosen letter variant from «Налаштування КП». Step 3 shows the chosen letter's subject and text open for editing; a changed subject or text is kept for this КП only (`letterSubject`, `letterBody`, null keeps the variant's) and the send draft uses it (round 2, item 14). The PDF follows the client's sample one to one (round 2, item 15): one A4 page per season with a header (logo, logo text, «Контакт вашого менеджера» with the manager's phone), the season banner (1600×640 JPG uploaded in «Налаштування КП → Знайомство», else a built-in summer or winter banner) faded to white on the left with the title (a word in *asterisks* in the accent colour) and subtitle, the main model card on the banner (name, season badge, fabric with composition and density, «від N грн» з ПДВ · за замовлення від 41 шт.), the five «Переваги» with icons, «Популярні моделі» with the assortment link and three model cards (photo, season badge, name, fabric, price, the product button), the prices note, the next step strip and the manager's contacts with the site. Prices are whole hryvnias rounded up (R-35); there are no requisites and no closing page; Roboto as in the sample.
- **R-18:** Sending an introduction offers the letter variants (the chosen one first) with marks filled from the sender's contact, and fills «Кому» with the recipient email. Everything else follows R-15.
- **R-19:** Any Manager, Director or Admin saves the current layout, models, fabrics and letter variant as a named «Готовий шаблон» (name up to 100, unique ignoring case). All staff see all templates; the author, Director or Admin delete one. Applying a template fills the selection again with current Catalog data and prices; a model or fabric that is no longer active is left empty with the reason.
- **R-20:** «Виріб з нуля» (owner 2026-11-04): an item of a КП «під запит» that is not in the Catalog. The manager names it, picks accessories and operations from the references (shared, with quantities; minutes for an operation without a norm) and one or more fabrics with metres; each fabric is a price row. Prices come from the Catalog sewing formula with the current settings and reference versions, never typed; they stay while the composition and fabrics stay (R-11), change when they change, and «Перерахувати» prices the saved composition again. The item is not added to the Catalog. Started from «Нове КП → КП з нуля» or «Додати виріб з нуля» in the products block.
- **R-21:** «Змінити склад» of a Catalog model (owner 2026-11-04, stage 5b): a sewing model in a КП can get its own composition. The panel starts from the model's Catalog composition: the fabric of each variant already in the КП with its metres, shared accessories, extra fabrics (for example a lining), services («послуги») and operations. The manager changes, removes or adds lines and fabrics; the item becomes a «Виріб з нуля» linked to its model (code, site link and season stay, subtitle «змінений склад моделі») and is priced as in R-20. The Catalog model does not change.
- **R-22:** «Історія змін» (stage 5c): every КП keeps a list of what happened, who did it and when: created (or copied from КП N), saved, sent (with recipients), repriced (number of changed prices), given to another manager (old → new), moved to the archive and restored. The editor shows it newest first in a side panel. Existing КП start with their creation and every sent letter.
- **R-23:** «Архів» (stage 5c) was removed by the client corrections of 2026-11-08: there is no archive action, tab or `archived` filter, and nothing is read-only because of it. A КП archived before keeps `ArchivedAt` only until the Director deletes it: it is not listed; `GET /api/crm/quotes/legacy-archive` gives their count and `DELETE …/legacy-archive` deletes them, returning to the list any КП kept by a production order. The columns `ArchivedAt`/`ArchivedByName` are dropped after that purge runs on production.
- **R-24:** «Копіювати» (stage 5c): a new draft with the next number, the same header, introduction and items with their saved prices, manual prices and compositions; the person who copies becomes its author and responsible. An archived КП can be copied. Prices are not recalculated: the manager presses «Перерахувати» when needed.
- **R-25:** Transfer of old Calculator КП (stage 6, owner 2026-11-04 after a full export): every non-deleted Calculator КП (its current version) comes to Brevi with its number, kind, status, client fields, author, responsible, dates, introduction layout and recipient, items with their saved texts and prices (shown flags, manual PPE prices with reason), and its history (created, every sent letter, every transfer) plus «Перенесено з калькулятора». Prices are not recalculated. Items are linked to the current Catalog by code (model `MOD-…` and fabric `FAB-…` → product and the variant of that fabric; PPE by site article, else by name). What cannot be linked is transferred as it is and named in the report: a missing model becomes a «Виріб з нуля» without composition (its «Перерахувати» says «Склад не перенесено з калькулятора»), a missing PPE a one-off PPE, a missing variant keeps its price but «Перерахувати» cannot update it. People are found among staff by e-mail; an unknown one is listed, and their КП go to the person who imports. A КП transferred before is skipped, so the import can run again; a number a new Brevi КП already took gets the next free number of that month and the old number in its history line. The Director or Admin runs it once: a dry run first, then the real run only after the owner reviews the report.
- **R-26:** A «Виріб з нуля» variant (client remark, 2026-11-04) is a set of 1–10 different fabrics with metres; its cost is the sum of those fabrics plus the shared accessories, services and operations. A КП item has 1–20 such variants, each priced separately, all saved, any one marked «рекомендуємо». The variant title is the fabric names joined by « + ». Variants with the same fabrics and metres are not allowed. Existing variants keep their one fabric.
- **R-27:** A Catalog model row in another fabric (client remark, 2026-11-04): next to the model's Catalog variants the manager adds any fabric from the Reference with its metres; the row is priced by the same formula from the model's current shared lines (accessories, services, extra fabrics, operations) and keeps its price on save until its fabric or metres change. «Перерахувати» prices it again from the model's current composition.
- **R-28:** The КП shows prices as numbers without the currency sign; the PDF names the recommended variant once, as a plain line under the name («Рекомендуємо.», with several variants «Рекомендуємо: <variant>.»), with no coloured badge and no tinted row, so only the R-38 line stands out (changed 19.12.2026 at the client's request).
- **R-29:** A Catalog item shows the product's main photo (card tab «Фото», full size): the catalogue search, the introduction setup, the editor and the PDF. An item without its own photo, or with a photo of the old site (brevi.com.ua, the imported КП), gets the main photo when the КП is opened or its PDF is built; saving keeps it. A photo picked with «Змінити фото» stays. Code: `Quotes/Catalog/QuoteItemPhotos.cs`.
- **R-30:** PDF layout «Класика+» (owner 2026-11-05, from the old Calculator sample КП 22-11-2026; concepts: [canvas](https://claude.ai/artifact/UedNTgi4ot6h29hRvBS4Ey), variant A with the note of variant B). First page header: logo, title, «№ … · від …», an orange line and the company requisites (name, ЄДРПОУ, ІПН, IBAN; address, site, e-mail); later pages: a short header with the logo, number and client. Under it «ДЛЯ» with the client company (or recipient) and the opening text from «Налаштування КП» (since R-35 one of 7 by the КП composition), then the VAT note. Items follow one another (a new page only when the next does not fit), numbered 01, 02…, with the photo, code, description and prices. A description line that goes on with a small letter is joined to the line before it. Prices: since R-35 tiles per variant; a quantity the client does not see has no tile; equal prices in neighbouring quantities become one tile («Ціна за 1 шт.», «до 40 шт.», «від 10 шт.»). The note before the footer is a dark block; the dark footer of every page carries the responsible manager's name, phone and e-mail, the site and «Сторінка N з M». Code: `Quotes/Pdf/QuotePdfPrices.cs`, `QuotePdfText.cs`, Infrastructure `Quotes/Pdf/QuotePdfDocument.cs`.
- **R-31:** Client corrections 2026-11-08: under every fabric of the КП editor (a new, saved, other-fabric or changed variant) the manager sees one line in one format: composition · density · price per metre · supplier, from the current Reference fabric (`GET /api/crm/quote-lookups/fabrics`). The supplier and the price are never in the PDF; the client text under the fabric (`Details`) and the PDF stay as they are. Code: `Quotes/FabricFacts/`, host `Crm/QuoteFabricFactsReader.cs`.
- **R-33:** Client corrections 2026-11-08: «Видалити КП» deletes a КП of any status with its items, history and sendings. Only the Director may delete for now (`QuoteActor.CanDelete`, the Director role); the access rights page will hand this right out. A КП with a production order that is not deleted stays: «КП не можна видалити: за ним є виробниче завдання.» Code: `Quotes/DeleteQuote/`, `Quotes/ProductionLinks/`, host `Crm/QuoteProductionOrders.cs` over the Production query `GetQuotesWithOrdersQuery`.
- **R-34:** Client corrections 2026-11-08: «Змінити фото → Завантажити своє» uploads a JPG, PNG or WebP photo (`POST /api/crm/quote-lookups/photos`) to the media library folder «Фото КП» and its CDN path; the editor puts its address into that one item only, the product does not get it. Code: `Quotes/Photos/`, host `Crm/QuotePhotoStorage.cs`.
- **R-35:** Client corrections 2026-11-08, stage 4: «Налаштування КП» drive every fixed text of the КП PDF. «Вступний текст у КП» has the 7 texts of the old Calculator (`pdf.intros`) and the PDF takes the one that fits the items the client sees: one PPE; one sewing model with one fabric; that model and one PPE; several sewing models or fabrics; several PPE; sewing and PPE; otherwise the fallback (embroidery does not change the case). Marks: `{recipient}` («для <client>», «для вас» without a client), `{sewingModel}`, `{fabricName}` (without the word «Тканина»), `{ppeItem}` and the manager's. `pdf.labels` hold the small texts: the contact line under the price note (`Контакт для зв’язку: {managerName} {managerPhone} {managerEmail}`), «арт.», «Переглянути товар на сайті», «Варіанти тканини», «Рекомендуємо», «Коментар до пропозиції». The response fills an empty text with the standard one; settings saved before keep working, and their single `introText` is no longer used. Prices are tiles (client item 5): a grey band with the quantity above the price, only the quantities the client sees, shifted left without gaps; a single price set is one row of tiles, fabric variants are rows with the name, composition and density on the left and their own tiles on the right. Equal neighbouring prices of a variant still become one tile. Client corrections round 2 (2026-11-08): the PDF prints prices rounded up to whole hryvnias (1 871,86 → 1 872 грн; the КП keeps the kopecks) and compares equal prices after rounding; the «ДЛЯ» block has its own heading and can be hidden (`pdf.labels.clientTitle`, `showClient`); a position (photo, texts, prices) is never split between pages: it moves whole to the next page, and only one taller than a page is split. Code: `Quotes/Pdf/QuotePdfIntro.cs`, `QuotePdfPrices.cs`, domain `Quotes/Settings/QuoteSettingsParts.cs`, Infrastructure `Quotes/Pdf/QuotePdfDocument.cs`.
- **R-36:** Fabric variants of a «Виріб з нуля» (client correction 2026-12-13, Юлія: «варіант 1 з Грети, варіант 2 з Марафону» without entering the product again). Each variant keeps its own fabrics (a combination stays a combination), its own metres, its own three prices and now its own full cost of one product (`QuoteItemOptions.FullCost`, numeric(12,2), null or ≥ 0). The cost is copied from the same calculation as the prices when the variant is priced (a new or changed «Виріб з нуля», a model row in another fabric R-27), kept with the prices on a save that does not change the composition and on «Копіювати», and replaced with the prices by «Перерахувати»; a row saved before R-36 gets its cost on the next applied «Перерахувати» without counting as a price change. The cost is for the manager only: `QuoteOptionResponse.fullCost`, never in the PDF or the letter. In the КП PDF each variant stays its own row with its own prices under «Варіанти тканини» (R-35), titled by its fabrics. Admin adds a variant from the item card («Варіант тканини»): a new variant starts as a copy of the last one (fabrics and metres) and the manager swaps a fabric keeping its metres. Code: domain `Quotes/Items/QuoteItemOption.cs` (`WithCost`), `Quotes/Shared/QuoteCustomSewingItemBuilder.cs`, `Building/QuoteItemsBuilder.cs`, `RepriceQuote/RepriceQuoteHandler.cs`; migration `AddQuoteOptionFullCost`.

Stage 4 design: `Quotes` gains `IntroLayout`, `RecipientEmail`, `LetterName` (null for a request КП). An introduction is saved by its own endpoints with pages of models (`productId`, `articleId`, optional saved `itemId`); the server turns them into ordinary sewing items with one option each (only від 41 шт. shown) through `QuoteItemsBuilder`, so saved prices stay until «Перерахувати» (R-11), and then checks the layout, seasons, main models and repeats. `crm.QuoteIntroTemplates` keeps a template as jsonb pages of `productId`/`articleId` with the product and fabric names for display. The editor reads the main models and letter names from `GET /api/crm/quote-lookups/introduction` (managers cannot read the settings) and season models from `searchCrmQuoteCatalog` with `season`. The PDF composer draws the catalogue for Introduction and the item table for Request.

Stage 5a design: a «Виріб з нуля» is a `QuoteItems` row of kind `CustomSewing` without `ProductId`; its accessories and operations are `crm.QuoteItemLines` (reference id, copied name and unit, quantity, manual minutes) and each fabric is an option with `FabricId` and `FabricMeters`. Crm prices it through the port `IQuoteSewingCalculator`; the host adapter sends the Catalog query `CalculateSewingCompositionQuery` once per fabric (the article evaluator and this query share `SewingPricingContext`: settings candidates, reference versions, blockers) and turns blockers into short reasons. Saving compares lines and fabrics with the saved item: unchanged keeps prices, changed prices again.

Stage 5b design: a changed model is a `CustomSewing` item that keeps `ProductId` of its model (the `CK_QuoteItems_Product` check allows it); a new one needs the model in the Catalog, a saved one keeps its texts. Line kinds grow by `Service` (reference id 0, `CostCode` = the Reference other-cost code) and `Fabric` (an extra shared fabric in metres), so a model's composition is carried without loss; `CalculateSewingCompositionQuery` prices `OtherCost` materials by their code. `GET /api/crm/quote-lookups/catalog/{productId}/composition` reads the model's composition through the port `IQuoteModelCompositionReader`; the host adapter uses the Catalog sewing card query `GetSewingArticleSummaryQuery`. «Перерахувати» prices a changed model from its saved composition, never from the Catalog variants.

Stage 5c design: `crm.QuoteEvents` (QuoteId cascade, Kind, actor id and name, Details up to 500, At) is a child of `Quotes` that the КП only adds to; `GET /api/crm/quotes/{id}/history` reads it. `Quotes` gains `ArchivedAt` and `ArchivedByName`; `POST …/archive` and `POST …/restore` take `version` and grow it; `getCrmQuotes` takes `archived` (default false). `POST …/copy` builds the copy in the domain (`Quote.CopyAs`) and numbers it through `QuoteNumbering`. The migration fills `Created` from `Quotes` and `Sent` from `QuoteSendings`.

Stage 6 design: `POST /api/crm/quote-import` (Admin, `importCrmQuotes`) takes the file written by `transfer/quotes_rows.py` from the Calculator export (`{dryRun, quotes}`); `ImportQuotesCommandValidator` checks its shape, `QuoteImportMapper` builds each КП through `Quote.Import` with Catalog/Reference rows from the port `IQuoteImportLookup` (host adapter over the Catalog overview and Reference lists) and KeepinCRM customers from `IQuoteStore.FindKeepinCustomersAsync`. All new КП are saved by one `SaveChanges` (one transaction). Already transferred numbers are read from `QuoteEvents` of kind `Imported` (the old number is in its details when it changed). No schema change: `QuoteEvents.Kind` is text, `Imported` is a new value. Runbook: [old КП transfer](../../../operations/data/migrations-and-seeding.md#old-кп-transfer).

### Stage 14 — embroidery and print typed in the КП (client corrections 2026-12-13, msg 37–38)

- **R-37** «Вишивка або нанесення» is an item of its own (kind `Decoration`): the manager picks «Вишивка» or «Нанесення», types the price of one piece. Since 2026-12-19 (client correction 15) the row has no quantity field and no sum and adds nothing to the КП: the API keeps an optional `quantity` only for rows saved before. The item has no price rows and no Catalog product; the PDF shows the service name, the description and one tile «Ціна за 1 шт.» with «… грн/шт.» (typed prices keep their kopecks). A saved «Ціна вишивки» calculation is still added with «Додати в КП» (kind `Embroidery`).
- **R-38** Embroidery and print can be included in the price of a product (sewing model, «Виріб з нуля», PPE, one-off PPE): the cost of each for one piece (0 or more) is added to every price the client sees, and the PDF shows, right under the product name, one bold line per service on the accent colour with its price for one piece: «У ціну виробу включено вишивку: 85 грн/шт.», «У ціну виробу включено шовкографію: 40 грн/шт.» (both lines when both are included; a zero cost, already in a manual price, shows the line without a price). It is not a note at the end, and the total of the КП does not change (changed 19.12.2026 at the client's request). Saved prices themselves do not change, so «Перерахувати» and manual PPE prices work as before. An `Embroidery` or `Decoration` item cannot include one.
- **R-39** The PDF does not show the internal kind of an item («Швейна продукція · готові варіанти тканини», «… · виріб з нуля», «ЗІЗ · разова позиція» and the like): under the name the client sees only the season and the code. The kind stays in the admin editor.

### Later stages

Editing the composition of a sewing model inside a КП with recalculation and the seamstress wage («Розцінка швачки»), export for production. A model from scratch, change history, archive, copy and the old КП transfer are done (stages 5a–6).

## Scenarios (stage 1)

| ID | Given | When | Then |
| --- | --- | --- | --- |
| SC-01 | Manager, active sewing model with two priced fabric variants, active PPE | Creates a КП, adds the model with both fabrics and the PPE, saves | Number `n-11-2026`, items in order, descriptions and prices from Catalog, all prices shown |
| SC-02 | Saved КП | Manager edits the description, hides «до 9 шт.», marks a recommended fabric, sets a manual PPE price with a reason, saves and reopens | Changes kept; source PPE price, reason and author kept; Catalog unchanged |
| SC-03 | Variant without published price; inactive model | Manager tries to add them | 409 with the reason; nothing saved |
| SC-04 | Two managers | Manager B lists or opens manager A's КП | Not listed; open returns 404 |
| SC-05 | Director | Lists КП, makes manager B responsible for A's КП | Sees all; B now sees it, A no longer does; author stays A |
| SC-06 | КП saved, then a fabric price rises and the new price is published | Opens the КП; then presses «Перерахувати» | Old prices on open; recalculation shows old → new and saves the new ones; manual PPE price kept |
| SC-07 | Two tabs on one КП | Both save | Second save 409 |
| SC-08 | One-off PPE without any positive shown price | Saves | 400 naming the field |

## Data (stage 1)

Schema `crm`, see [Crm schema](../../../architecture/data-model/crm.md). Catalog, Reference and Identity ids are stored as values, without foreign keys; `CustomerId` points to a Crm customer without a foreign key, and the KeepinCRM sync keeps customers that a КП uses.

| Table | Key columns |
| --- | --- |
| `Quotes` | `Id` (bigint identity), `Number` (unique), `NumberYear`, `NumberMonth`, `NumberSequence` (unique triple), `Kind`, `Status`, `InternalName`, `CustomerId`, `RecipientName`, `CompanyName`, `ClientComment`, `ManagerNote`, `AuthorUserId`, `AuthorName`, `ResponsibleUserId`, `ResponsibleName`, `CreatedAt`, `UpdatedAt`, `Version` (concurrency) |
| `QuoteItems` | `Id`, `QuoteId` (cascade), `Position`, `Kind` (`Sewing`, `Ppe`, `OneOffPpe`, `CustomSewing`, `Embroidery` from [EMB-001](../005-embroidery-price/README.md) R-12), `ProductId` (Catalog; null for one-off PPE, «Виріб з нуля» and embroidery), `EmbroideryCalculationId`, `Code`, `Name`, `Subtitle`, `Description`, `SiteUrl`, `PhotoUrl`, `Season`, `SupplierUrl` |
| `QuoteItemOptions` | `Id`, `ItemId` (cascade), `Position`, `ArticleId` (Catalog), `FabricId` (Reference), `Title`, `Details`, `IsRecommended`, for each tier (`Retail`, `Wholesale`, `Large`): `<Tier>Source`, `<Tier>Manual`, `<Tier>Shown`, plus `ManualReason`, `ManualByUserId`, `ManualByName`, `ManualAt`, `PricesTakenAt`, `FabricMeters` (R-20), `FullCost` (R-36) |
| `QuoteItemLines` | `Id`, `ItemId` (cascade), `Position`, `Kind` (`Accessory`, `Operation`, `Service`, `Fabric`), `ReferenceId` (0 for a service), `CostCode` (service), `Name`, `Unit`, `Quantity`, `ManualMinutes` (R-20, R-21) |
| `QuoteEvents` | `Id`, `QuoteId` (cascade), `Kind`, `ActorUserId`, `ActorName`, `Details`, `At` (R-22); `Quotes` also has `ArchivedAt`, `ArchivedByName` (R-23, kept until the purge of the old archive) |

Money is `numeric(12,2)` as Catalog publishes it. A save replaces the item rows (new ids in the response). Rollback: the previous image keeps working with the new tables unused; the dropped Codex tables are not restored with data.

## Reads from other modules (adapters in Host.Api)

| Port (Crm.Application) | Source | Used for |
| --- | --- | --- |
| `IQuoteCatalogReader` (`Host.Api/Crm/QuoteCatalogReader.cs`) | Catalog «Товари» overview (published variant prices, PPE rule prices, problems), product admin detail (main visible photo), Reference fabrics (`ProposalDescription`, composition, density, price, supplier) | Picker search, adding and repricing items |
| `IQuoteStaffReader` (`Host.Api/Crm/QuoteStaffReader.cs`) | Identity users with Manager or Admin role, not blocked | Responsible person list, actor names |

Clients come from the same module (`/api/crm/customers`).

## API (stage 1)

Contract: [OpenAPI](../../../contracts/openapi.json). Every operation needs a signed-in Manager or Admin (the Director also holds Admin); ownership is checked in the handlers.

| Operation | Endpoint |
| --- | --- |
| `getCrmQuotes` | `GET /api/crm/quotes?search=&status=&responsibleUserId=&archived=&page=&pageSize=` (50 per page, max 100, newest change first) |
| `getCrmQuote` | `GET /api/crm/quotes/{id}` |
| `createCrmQuote` | `POST /api/crm/quotes` → 201 with the number |
| `saveCrmQuote` | `PUT /api/crm/quotes/{id}` with `version`; the whole editable content |
| `deleteCrmQuote` | `DELETE /api/crm/quotes/{id}?version=` (Director, any status, not with a production order, R-33) |
| `setCrmQuoteResponsible` | `PUT /api/crm/quotes/{id}/responsible` (Admin) |
| `repriceCrmQuote` | `POST /api/crm/quotes/{id}/reprice` with `version`, `apply` |
| `searchCrmQuoteCatalog` | `GET /api/crm/quote-lookups/catalog?kind=Sewing\|Ppe&season=&search=&page=&pageSize=` |
| `getCrmQuoteStaff` | `GET /api/crm/quote-lookups/staff` (Admin) |
| `getCrmQuoteSendDraft` | `GET /api/crm/quotes/{id}/send-draft` (stage 3) |
| `sendCrmQuote` | `POST /api/crm/quotes/{id}/send` with `version`, `to`, `subject`, `body`; 409 with the reason on failure |
| `connectCrmMailbox` / `disconnectCrmMailbox` | `POST /api/crm/mailboxes/{userId}/connect` with `returnPath`, `DELETE /api/crm/mailboxes/{userId}` |
| `createCrmQuoteIntroduction` / `saveCrmQuoteIntroduction` | `POST /api/crm/quote-introductions`, `PUT /api/crm/quote-introductions/{id}` with `version` (stage 4); `getCrmQuote` returns the `introduction` block |
| `getCrmQuoteIntroductionSetup` | `GET /api/crm/quote-lookups/introduction`: main models with fabrics, letter variant names |
| `getCrmQuoteCatalogProducts` | `GET /api/crm/quote-lookups/products?ids=` (up to 20): current data of chosen models |
| `calculateCrmQuoteCustomSewing` | `POST /api/crm/quote-lookups/custom-sewing-price`: «Виріб з нуля» price per fabric, line names, minutes and labour, or problems; nothing saved (R-20) |
| `getCrmQuoteModelComposition` | `GET /api/crm/quote-lookups/catalog/{productId}/composition`: the Catalog composition of a sewing model for «Змінити склад»; 404 when it is not a sewing model (R-21) |
| `getCrmQuoteHistory` | `GET /api/crm/quotes/{id}/history`: «Історія змін», newest first (R-22) |
| `getCrmLegacyArchivedQuotes` / `purgeCrmLegacyArchivedQuotes` | `GET` / `DELETE /api/crm/quotes/legacy-archive`, Director only (R-23) |
| `uploadCrmQuotePhoto` | `POST /api/crm/quote-lookups/photos`, multipart `file` (R-34) |
| `copyCrmQuote` | `POST /api/crm/quotes/{id}/copy` → 201 with the new КП (R-24) |
| `importCrmQuotes` | `POST /api/crm/quote-import` with `dryRun` and the Calculator КП → report (R-25, Admin) |
| `getCrmQuoteIntroTemplates` / `createCrmQuoteIntroTemplate` / `deleteCrmQuoteIntroTemplate` | `GET`, `POST /api/crm/quote-intro-templates`, `DELETE /api/crm/quote-intro-templates/{id}` |

Every command and query with input has a FluentValidation validator (lengths, ranges, paging, item kinds, no manual sewing price, one row for PPE, one recommended variant); Catalog-dependent rules (active product, published price, manual reason) are checked by `QuoteItemsBuilder` and return 409 or 400 with a Ukrainian message.

## Map (stage 1, actual)

The file map is in the [feature card](../../../features/crm/clients-and-quotes.md#кп-commercial-proposals). Tests: `tests/UnitTests/Crm/Quotes/`, `tests/IntegrationTests/Crm/Quote*Tests.cs`.

## Stages

| Stage | Scope | Status |
| --- | --- | --- |
| 1 | Backend in Crm and Admin pages «КП» (list) and «Товари та ціни» (editor): R-01–R-12 | done 2026-11-04 |
| 2 | «Налаштування КП» and PDF: R-13, R-14 | done 2026-11-04 |
| 3 | Gmail per manager and sending: R-15 | done 2026-11-04 |
| 4 | КП для знайомства and templates: R-16–R-19 | done 2026-11-04 |
| 5a | «Виріб з нуля»: R-20 | done 2026-11-04 |
| 5b | «Змінити склад» of a Catalog model: R-21 | done 2026-11-04 |
| 5c | History, archive, copy: R-22–R-24 | done 2026-11-04 |
| 6 | Old Calculator КП transfer: R-25 | done 2026-11-04 |
| 7 | Client remarks: multi-fabric variants, model in another fabric, no currency sign: R-26–R-28 | done 2026-11-04 |
| 8 | Main product photo everywhere in the КП: R-29 | done 2026-11-05 |
| 9 | PDF layout «Класика+» from the old КП sample, preview before sending in Admin: R-30 | done 2026-11-05 |
| 10 | Client corrections 2026-11-08, stage 1 (editor): manager fabric line R-31 | done 2026-11-08 |
| 11 | Client corrections 2026-11-08, stage 3 (lifecycle): archive removed R-23, delete R-33, own photo R-34 | done 2026-11-08; the purge on production waits for the owner |
| 12 | Client corrections 2026-11-08, stage 4 (PDF from settings, intro by composition, price tiles): R-35 | done 2026-11-08 |
| 13 | Client correction 2026-12-13: fabric variants of a «Виріб з нуля» with their own cost: R-36 | done 2026-12-13 |
| 14 | Client corrections 2026-12-13: embroidery or print as a row or in the product price, no internal kind in the PDF: R-37–R-39 | done 2026-12-13 |
| 15 | Client correction 2026-12-19: a «Вишивка» or «Нанесення» row shows only the piece price, no quantity and no sum (R-37); migration `RelaxQuoteDecorationQuantity` | done 2026-12-19 |

Admin screens: brevi-web [QTE-001 screens](https://github.com/Weretik/brevi-web/blob/master/docs/specs/admin/quotes/001-quotes/README.md).

## Open questions

- Who may press «Передати розрахунок» besides Director and Admin: the old cabinet showed it to managers too. Until answered only Director and Admin assign (owner 2026-11-04).
