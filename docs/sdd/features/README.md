# BreviERP backend feature map

**Static code check completed:** 2026-10-16. This map covers current HTTP scenarios by module; the [system map](../architecture/overview/system-map.md) says which module owns what. Each description explains the entry point, components, data, and cross-module relationships; [SDD](../specs/README.md) holds decisions and delivery history. When adding a feature or changing its structure, update its description and this index in the same change.

See the feature card's “Code structure” section for actual file paths and roles, “Structure diagram” for the flow between parts, and “Tests” for test files and the focused run command.

## Catalog

Products:

- [Catalog products](catalog/products.md) — create, read, replace, and delete Sewing/PPE products; the «Товари» page overview (section, season, check, current site link, quote description). Planned modules: [«Контент сайту»](../specs/content/001-site-content/README.md).
- [Model passports](catalog/model-passports.md) — one PDF passport per sewing model from the Media library: card attach/replace/remove, bulk auto-link by article numbers in file names, «Без паспорта» chip, reader for other modules.
- [Product categories](catalog/categories.md) — Admin CRUD and Storefront list.
- [Sewing Articles and composition](catalog/sewing-composition.md) — sale SKUs, shared/Article material norms, shared operations and review readiness.

Pricing API (start with Sewing or PPE pricing):

- [Sewing Article pricing](catalog/sewing-pricing.md) — versioned inputs, strict calculation, saved snapshots/publication API and private custom arithmetic adapter.
- [PPE pricing](catalog/ppe-pricing.md) — versioned supplier offers, exact rule scope and three-tier calculation.
- [PPE supplier price import](catalog/ppe-supplier-prices.md) — «Імпорт цін»: supplier sources, discounts, Insight XML and СЕМТО PDF uploads with preview, Monday 09:00 АВ-Центр/3C-Маркет/Перчатка-центр/Трєле cabinet updates, «Оновити зараз».
- [Current pricing boundaries](catalog/pricing-cutover.md) — Product reads carry metadata only; prices come from the pricing APIs.
- [Reference pricing versions](reference/pricing-input-versions.md) — Reference-owned cost and norm versions used by pricing.

Pricing data operations (local `Host.Seed` jobs, not HTTP), in run order:

- [Catalogue import](catalog/catalog-import.md) — frozen source, transactional model/Article/PPE transfer, provenance, reconciliation and dedicated cloud job with target/source pins.
- [Imported pricing readiness](catalog/pricing-readiness.md) — full strict inventory before review/activation.
- [Frozen-source pricing input review](catalog/pricing-input-review.md) — per-field source checks and activation holds.
- [Explicit local pricing activation](catalog/pricing-activation.md) — reviewed plan, confirmation/publication and progress.

## Reference

- [Fabrics](reference/fabrics.md) — CRUD, list reads and import of the Calculator sheet «Тканини».
- [Colours](reference/fabric-colors.md) — «Кольори» of «Матеріали»: the sheet colours list, CRUD; the workshop picks colours only from it.
- [Garment accessories](reference/garment-accessories.md) — CRUD, list reads and import of the Calculator sheet «Фурнітура».
- [Garment parts](reference/garment-parts.md) — CRUD and list reads.
- [Sewing operations](reference/garment-part-operations.md) — CRUD, list reads, and import of the Calculator sheet «Операції».
- [Reference pricing versions](reference/pricing-input-versions.md) — atomic numeric-edit history and explicit service-cost revisions (also listed under Catalog pricing).
- [Pricing parameters](reference/pricing-parameters.md) — «Параметри ціноутворення»: sheet «Налаштування цін» (parameters + PPE markup rules), CRUD and one-time sheet import.
- [Product sections](reference/product-sections.md) — «Типи і розділи»: sewing and PPE sections, CRUD and one-time sheet import.

## Identity

- [User session](identity/session.md) — Admin sign-in with the session cookie, CSRF, lockout, first administrator.
- [Staff accounts](identity/staff-accounts.md) — «Користувачі»: administrators and the director create, re-role, block, reset and delete staff accounts.
- [Access rights](identity/access-rights.md) — «Права доступу»: per-role pages and actions, new roles; every work page's API checks them.
- [Own profile](identity/own-profile.md) — «Мій кабінет»: own name and photo for every staff member; phone, email and password for administrators.
- [CLI access tokens](identity/cli-access-tokens.md) — personal access tokens `Bearer brv_…` for the admin CLI and a terminal agent: «Мій кабінет → Токени CLI», the director's «Доступ через CLI» switch, sign-in with the owner's rights.

## Accounting

- [Client debts from the start date «Взаєморозрахунки»](accounting/receivables.md) — the client card's debt counts deals and payments from the director's start date, plus a client's opening balance; older deals are shown apart.
- [«Бухгалтерія»](accounting/finance.md) — «Рахунки і каси» with balances, «Категорії» (two levels), «Операції», «Перекази», «Огляд», «Контрагенти» and «Потребують перевірки» for the current books and «Домашня бухгалтерія», change log; Director only.

## Counterparties

- [Clients](counterparties/customers.md) — customers and contacts from KeepinCRM: CRUD, merge, requestId replay, KeepinCRM refresh of the whole card (contacts, notes, creation date), the card's change history, the card's files «Файли» (CP-003), several legal entities and alternative names «Юридичні особи та назви» (CP-004); `/api/counterparties/customers`.
- [Suppliers](counterparties/suppliers.md) — CRUD, list reads and KeepinCRM refresh; delete is 409 while a fabric or accessory names the supplier; `/api/counterparties/suppliers`.

## Crm

- [КП](crm/clients-and-quotes.md) — КП (commercial proposals) stages 1–6: create, «Товари та ціни», reprice, give to a manager, settings, PDF, Gmail, introductions, «Виріб з нуля», history, archive, copy, old КП transfer.
- [Embroidery price](crm/embroidery-price.md) — «Ціна вишивки»: live cost and three prices of embroidery or chevrons; settings for Director and Admin; «Збережені», «Додати в КП», «Макет» and the link to production orders.
- [Manager tasks](crm/manager-tasks.md) — Director and Admin give tasks to managers and track workload; managers move them on the «Мої завдання» kanban; «Оновити з KeepinCRM» brings KeepinCRM tasks into the same list (TSK-002, temporary import, idempotent upsert by task id).
- [Site requests](crm/site-requests.md) — the site form «Заявка» saves a request (file to the CDN) and the bot posts it to the groups ticked on «Нагадування»; managers take and close requests on «Заявки з сайту».
- [Leads](crm/leads.md) — one lead aggregate from the AI sheet «Лиды Brevi», KeepinCRM leads and «Додати лід»; the «Ліди» table with owner rules; «Мій день» with own leads and tasks of today or a chosen day, overdue ones apart, and own tasks; calls make «Подзвонити» tasks; a lead becomes a client card once; statistics and references in «Адміністрування».

## Deals

- [Deals «Угоди»](deals/deals.md) — own module and schema `deals` (DEAL-001): every KeepinCRM agreement, archived too, with its client link, stage, funnel, responsible, total, result and lines; list with search, stage, client, responsible and opened-period filters, a card, «Нова угода» and «Редагувати» in Brevi (DEAL-002: client required, sums from lines, `requestId`, version), retro bonus with the salary sum, stages only from «Етапи угод», the responsible a Brevi employee, «Видалити» with a warning about linked records (DEAL-003), and «Оновити з KeepinCRM» (temporary import, idempotent upsert by agreement id, never over a deal changed or deleted in Brevi).

## Telephony

- [Telephony «Дзвінки Binotel»](telephony/binotel-calls.md) — own module and schema `telephony` (TEL-001): Binotel calls from the webhook and the background task (whole history in 24-hour windows), the client card tab «Дзвінки» matched by contact phones, «Слухати» with a fresh recording link, and «Телефонія Binotel» (status, internal numbers → managers). Off without the Binotel secrets.

## Correspondence

- [Correspondence «Листування»](correspondence/letters.md) — own module and schema `correspondence` (MAIL-001): letters of the managers' work Gmail in the client and lead cards by every e-mail of the card, opened with their files; each manager connects their own mailbox and sorts their own «Нерозібрані листи»; the background task «Листування Gmail» reads new letters and two years of history.

## Shipping

- [Shipping «Відправки»](shipping/customer-shipments.md) — own module and schema `shipping` (SHP-001): the client card tab «Відправки» with the client's delivery addresses (one default) and Nova Poshta waybills (ТТН) that keep a copy of the address, «Оновити статус», the hourly background task «Статуси Нової пошти», and «Адміністрування → Нова пошта». Statuses are off without the Nova Poshta key.

## ManagerPayroll

- [«Зарплата менеджерів»](manager-payroll/manager-payroll.md) — own module and schema `manager_payroll` (MPAY-001): the service managers' salary of a month from their prepaid deals without the retro bonus, a fixed part by days worked, rates from a month on, the deals left out with the reason, «Виплатити» that freezes the month and writes the expense to «Бухгалтерія», and «Скасувати виплату». Only the director by default.

## Ai

- [AI settings «Налаштування ШІ»](ai/ai-settings.md) — the OpenAI key (encrypted, write-only), fast and strong models with prices, on/off, monthly limit and use, extra rules per request kind; Admin.

## Purchasing

- [Purchase invoices «Рахунки на закупку»](purchasing/purchase-invoices.md) — register of purchase invoices from the Google Sheet «финансы»: sync, problems with reasons, search, supplier link and note, invoice facts read by AI with a kopeck check or uploaded as JSON; Director only.

## Content

- [Product pages «Контент → Товари»](content/product-pages.md) — the site page of each Catalog product: «Показувати на сайті», address, name, SEO, short facts, description and characteristics in Ukrainian and Russian; Admin edits, Manager reads. Also the anonymous read-only catalog of the public site `/api/public/catalog`.
- [Site categories «Контент → Розділи»](content/site-categories.md) — the two-level category tree of the public site: add, edit, move, reorder, hide and delete categories and subcategories; name, SEO and text in Ukrainian and Russian; Admin edits, Manager reads.
- [Redirects «Контент → Переадресації»](content/redirects.md) — 301 redirects of the public site: list, add, change, delete, one-time transfer of the old-site addresses, automatic redirects when a page address changes; the anonymous list `/api/public/redirects`. Admin edits, Manager reads.
- [SEO settings «Контент → Налаштування SEO сайту»](content/seo-settings.md) — analytics ids, search-console verification codes and the default sharing picture of the public site; the anonymous `/api/public/site-settings`. Admin edits, Manager reads.
- [Site pages «Контент → Сторінки сайту»](content/site-pages.md) — search titles and descriptions of the fixed pages of the public site in two languages; the anonymous `/api/public/site-pages`. Admin edits, Manager reads.
- [SEO overview «Контент → SEO-огляд»](content/seo-overview.md) — read-only list of what the public site misses for search: empty or too long texts, repeated titles, missing Russian, unfilled site settings. Admin and Manager view.
- [Company facts «Контент → Контакти та компанія»](content/site-company.md) — company phone, email, address, hours, client managers, payment details and links of the public site; the anonymous `/api/public/company`. Admin edits, Manager reads.
- [Site pictures «Наші роботи» and «Сертифікати»](content/site-galleries.md) — photos of works and certificate documents of the public site as whole lists, their transfer into the «Фото» library; the anonymous `/api/public/galleries`. Admin and SEO edit, Manager reads.
- [Articles «Контент → Статті»](content/articles.md) — articles of the public site: address, date, «Показувати на сайті», cover, title, SEO and text with pictures from «Фото» in Ukrainian and Russian; Admin edits, Manager reads.

## Media

- [Media library «Медіатека»](media/library.md) — «Бібліотека фото»: folders and subfolders on the Brevi CDN, upload, search by name or folder, move and delete; products keep the photo id. PDF documents (model passports, own page `model-passports`) with page count and a byte stream for pdf.js. «Файли виробничих завдань» is a Production read, see [production orders](production/production-orders.md).

## Production

- [Workshop references «Швейний цех»](production/workshop-references.md) — workers of the workshop, fabric norms per sewing model, payroll coefficients from «Параметри ціноутворення» (stage 1 of the «Цех» port).
- [Production orders «Виробничі завдання»](production/production-orders.md) — orders from КП «під запит» (any saved one, client corrections item 9) with snapshot, history, copy, soft delete and transfer of old orders (stage 2); stages, shipments, close/cancel, files on the CDN (all of them listed in «Медіатека → Файли виробничих завдань»), one Telegram message to the workshop group, «Налаштування цеху» (stage 3).
- [Work log and sewing forecast](production/work-log.md) — «Журнал робіт» with rate snapshot, over-plan reasons and cancelling, «Робота» of an item, «Прогноз пошиття» with the saved queue, transfer of the old log (stage 5).
- [Timesheet and payroll](production/payroll.md) — «Робочий час» with change history, «Зарплата» of a month from the work log and «Параметри ціноутворення», payments and adjustments, closing a month (stage 6).
- [Workshop reports and overview](production/reports.md) — «Звіти цеху» of whole months with output at the КП price, pay, fabric issued, stock and a comparison; a closed month keeps its report; «Огляд виробництва» on the admin home (stage 7).
- [Workshop archive «Архів цеху»](production/archive.md) — read-only «ГРАФИК работы» and old requests of the old «Цех», search and dates, transfer with a preview (stage 8).

## Warehouse

- [Fabric stock «Склад тканин»](warehouse/fabric-stock.md) — own module and schema `warehouse` (WH-001…WH-006): pairs of fabric and colour with alias groups, «Залишки», «Рух тканини», «Початкові залишки», opening, receipt, issue without an order, «Уточнити», edit, void and restore of movements with «Історія правок», operation ids, reservation from the workshop norms, issues to order items by actual cutting with a saved item plan, consumption summary, the reports «План і факт», «Бронь і що замовити», «Вартість складу» and «Фурнітура до замовлення», «Перенесення з v133» (the whole stock from the D1 export of the old «Цех», dry run first); «Звіти цеху» read it through a port.

## Reminders

- [Telegram reminders](reminders/telegram-reminders.md) — deadline tasks, working-day Telegram cards at 09:00 Kyiv with «Виконано» / «Нагадати пізніше», period history, chats and extra days off.

## ActivityLog

- [Staff activity log «Журнал дій»](activity-log/staff-activity-log.md) — own module and schema `activity_log` (ACT-001, ADR-0016): aggregates raise domain events, the module's describer turns them into `activity.recorded` outbox messages in the same save, ActivityLog stores each once; «Адміністрування → Журнал дій» lists who created, changed or deleted what, filtered by person, role (managers by default), period, object type, action and title.

## Scheduling

- [Background tasks «Фонові задачі»](scheduling/background-tasks.md) — own module and schema `scheduling` (SCH-001): one Cloud Scheduler tick a minute sends the outbox and starts the `brevierp-tasks` job for due tasks; schedules in the database, last success and failure, history and «Запустити зараз» on «Адміністрування».

## Platform access

- Diagnostics: [request tracing and log correlation](platform/request-tracing.md) (PLT-004, ADR-0017) — production requests as traces in Google Cloud Trace, JSON logs linked to them.
- Performance: [read cache](platform/read-cache.md) (PLT-005, ADR-0021) — public site reads and access rights kept in memory for a short time through HybridCache, dropped by tag after a command.
- Side effects: the [transactional outbox](../operations/jobs/outbox.md) retries Telegram posts and the pricing settings hand-off through `POST /internal/outbox/dispatch` (Cloud Scheduler, every minute).

- API address: the [Cloudflare API proxy](../operations/deployment/cloudflare-api-proxy.md) serves `api.brevi.com.ua`; only sign-in, the Telegram webhook and public storefront categories are anonymous ([roles and policies](../architecture/security/authorization/roles-and-policies.md#current-anonymous-exceptions)).
