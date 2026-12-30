# Feature specifications

This is an index of project decisions and delivery; the [implemented feature map](../features/README.md) points to the architecture of the current code. Check each item's README and code for its status.

| Module   | Specification                                                                                            | Status                                                                                                             |
| -------- | -------------------------------------------------------------------------------------------------------- | ------------------------------------------------------------------------------------------------------------------ |
| Catalog  | [001 product and product page](catalog/001-product-page/README.md)                                       | complete                                                                                                           |
| Catalog  | [002 Sewing Articles and calculation composition](catalog/002-sewing-articles-and-composition/README.md) | implemented; local catalogue import verified; dedicated cloud import locally verified 2026-11-02, not deployed                                             |
| Catalog  | [003 Brevi-owned product pricing (sheet parity)](catalog/003-sheet-pricing-parity/README.md)             | Sewing and PPE pricing implemented and verified locally 2026-10-25                                                 |
| Catalog  | [004 Sewing composition structure](catalog/004-sewing-composition-structure/README.md)                   | structural remediation complete 2026-10-25                                                                         |
| Catalog  | [005 Import and pricing responsibility decomposition](catalog/005-import-pricing-structure/README.md)    | structural remediation verified                                                                                    |
| Catalog  | [006 «Товари» page from the Calculator sheet](catalog/006-products-page/README.md) | backend implemented 2026-11-03 |
| Catalog  | [007 Sewing product card](catalog/007-sewing-product-card/README.md) | backend implemented 2026-11-03 |
| Catalog  | [008 PPE product card](catalog/008-ppe-product-card/README.md) | backend implemented 2026-11-03 |
| Catalog  | [009 Product creation from the Admin pages](catalog/009-product-create-pages/README.md) | backend implemented 2026-11-03 |
| Catalog  | [010 Product import from the Calculator sheet](catalog/010-sheet-product-import/README.md) | backend implemented 2026-11-03, not applied |
| Catalog  | [011 Prices on the «Товари» list and recalculation](catalog/011-product-list-prices/README.md) | backend implemented 2026-11-03; recalculation superseded by 012 |
| Catalog  | [012 Automatic Sewing price publication](catalog/012-sewing-price-auto-publication/README.md) | backend implemented 2026-11-03 |
| Catalog  | [013 «Товари» list in one server request](catalog/013-product-list-page/README.md) | backend implemented 2026-11-03 |
| Catalog  | [014 No review or check marks](catalog/014-remove-review-marks/README.md) | backend implemented 2026-11-03 |
| Catalog  | [015 Fabric variants](catalog/015-fabric-variants/README.md) | backend implemented 2026-11-03 |
| Catalog  | [016 Sewing card in one request](catalog/016-sewing-card-one-request/README.md) | backend implemented 2026-11-04 |
| Catalog  | [017 PPE supplier price import («Імпорт цін»)](catalog/017-ppe-supplier-price-import/README.md) | stages 1–3 backend implemented 2026-11-04 |
| Catalog  | [018 Product photos, old-site photo import and the active switch](catalog/018-product-photos-and-old-site-import/README.md) | implemented 2026-11-04 |
| Catalog  | [020 Model passports («Паспорти моделей»), PDF documents in the Media library](catalog/020-model-passports/README.md) | stage 1 (backend) implemented 2026-12-09 ([audit](catalog/020-model-passports/audit.md)); Admin in brevi-web |
| Content  | [001 «Контент сайту» site content](content/001-site-content/README.md) | planned only (draft) |
| Content  | [002 «Контент → Товари» product pages for the site](content/002-product-pages/README.md) | stage 1 (module, admin API) implemented 2026-11-11 |
| Content  | [003 «Контент → Розділи» categories of the site](content/003-site-categories/README.md) | stages 1–5 implemented 2026-11-11 (stages 2 and 5 in brevi-web) |
| Content  | [004 «Контент → Статті» articles of the site](content/004-articles/README.md) | stages 1 (admin API), 3 (old-site transfer) and 4 (public API) implemented 2026-11-11; the site reads it in brevi-web |
| Content  | [005 «Контент → Переадресації» redirects of the site](content/005-redirects/README.md) | implemented 2026-11-11 (stage 2 in brevi-web) |
| Content  | [006 «Контент → Налаштування SEO сайту»](content/006-seo-settings/README.md) | implemented 2026-11-11 (backend and brevi-web) |
| Content  | [007 «Контент → Сторінки сайту»](content/007-site-pages/README.md) | stage 1 (backend) implemented 2026-11-11; stage 2 in brevi-web |
| Content  | [008 «Контент → SEO-огляд»](content/008-seo-overview/README.md) | stage 1 (backend) implemented 2026-11-11; stage 2 in brevi-web |
| Content  | [009 «Контент → Контакти та компанія»](content/009-site-company/README.md) | stage 1 (backend) implemented 2026-11-11; stage 2 in brevi-web |
| Content  | [010 Main texts and frequent questions of the site pages](content/010-site-page-texts/README.md) | stage 1 (backend) implemented 2026-11-11; stage 2 in brevi-web |
| Content  | [011 «Наші роботи» and «Сертифікати» in the «Фото» library](content/011-site-galleries/README.md) | stage 1 (backend) implemented 2026-11-11; stage 2 in brevi-web |
| Catalog  | [Admin product category list](catalog/admin-product-list/README.md)                                      | verified 2026-07-27                                                                                                |
| Catalog  | [Media files](catalog/media-files/README.md)                                                             | history; moved to Media MED-001                                                                                    |
| Catalog  | [Early product snapshot](catalog/product-page/README.md)                                                 | history; superseded by 001                                                                                         |
| Counterparties | [001 «Контрагенти»: clients and suppliers in one module (CP-001)](counterparties/001-counterparties-module/README.md) | release 1 implemented 2026-12-09; release 2 done 2026-12-16 |
| Counterparties | [002 Full client cards from KeepinCRM and the card's change history (CP-002)](counterparties/002-keepincrm-full-client-cards/README.md) | backend implemented 2026-12-13; Admin card tabs in brevi-web |
| Counterparties | [003 Files of a client card «Файли» (CP-003)](counterparties/003-customer-files/README.md) | backend implemented 2026-12-19; Admin tab in brevi-web |
| Counterparties | [004 Several legal entities and names in one client card (CP-004)](counterparties/004-customer-legal-entities/README.md) | backend implemented 2026-12-21; Admin in brevi-web |
| Crm      | [Clients, quotes and custom sewing](crm/001-clients-quotes-custom-sewing/README.md) | history only: the quote, custom sewing, PDF, delivery and archive code was removed 2026-11-04 (replaced by 003); clients stay |
| Crm      | [002 Clients from KeepinCRM](crm/002-keepincrm-clients/README.md) | backend implemented 2026-11-02 |
| Crm      | [003 «КП» commercial proposals (QTE-001)](crm/003-quotes/README.md) | stages 1–4 and 5a («Виріб з нуля») implemented 2026-11-04; 5b–6 planned |
| Crm      | [004 Manager tasks and kanban (TSK-001)](crm/004-manager-tasks/README.md) | backend implemented 2026-11-04; Admin in brevi-web |
| Crm      | [005 «Ціна вишивки» (EMB-001)](crm/005-embroidery-price/README.md) | stage 1 (Розрахунок + Налаштування) implemented 2026-11-04 |
| Crm      | [006 «Ліди» (LEAD-001)](crm/006-leads/README.md) | backend implemented 2026-11-08; Admin in brevi-web |
| Crm      | [007 «Заявки з сайту» (LEAD-002)](crm/007-site-requests/README.md) | backend implemented 2026-11-11; Admin and site in brevi-web |
| Crm      | [008 Client and supplier cards (CARD-001)](crm/008-counterparty-cards/README.md) | backend implemented 2026-11-27; Admin cards in brevi-web |
| Crm      | [009 KeepinCRM tasks in the task list (TSK-002)](crm/009-keepincrm-tasks/README.md) | backend implemented 2026-12-09; Admin button in brevi-web |
| Crm      | [010 A lead becomes a client (LEAD-003)](crm/010-lead-to-client/README.md) | backend implemented 2026-12-30; Admin in brevi-web; three decisions wait for the client |
| Reference | [001 Suppliers from the Calculator and KeepinCRM](reference/001-suppliers-keepincrm/README.md) | implemented 2026-11-02; live KeepinCRM run pending secret |
| Reference | [002 Fabrics and accessories from the Calculator sheet](reference/002-fabrics-accessories-sheet/README.md) | implemented 2026-11-02 |
| Reference | [003 Operations from the Calculator sheet](reference/003-operations-sheet/README.md) | implemented 2026-11-02 |
| Reference | [004 Pricing parameters from the Calculator sheet](reference/004-pricing-parameters-sheet/README.md) | backend implemented 2026-11-02 |
| Reference | [005 Product sections from the Calculator sheet](reference/005-product-sections-sheet/README.md) | backend implemented 2026-11-03 |
| Reference | [006 Colours «Кольори», picked from the list in the workshop](reference/006-fabric-colors/README.md) | backend implemented 2026-11-11 |
| Media | [001 «Фото» photo library with folders](media/001-media-library/README.md) | stage 1 backend implemented 2026-11-03 |
| Media | PDF documents and the tab «Паспорти моделей»: see [Catalog 020](catalog/020-model-passports/README.md) | stage 1 (backend) implemented 2026-12-09 |
| Production | [001 «Швейний цех»: module, head of the workshop, references](production/001-workshop-references/README.md) | stage 1 implemented 2026-11-04 |
| Production | [002 Production orders from КП](production/002-production-orders/README.md) | stage 2 implemented 2026-11-04 |
| Production | [003 Stages, shipments, files, Telegram](production/003-order-tracking/README.md) | stage 3 implemented 2026-11-04 |
| Production | [004 Fabric stock](production/004-fabric-stock/README.md) | stage 4 implemented 2026-11-04; moved to Warehouse WH-001 |
| Production | [005 Work log and sewing forecast](production/005-work-log/README.md) | stage 5 implemented 2026-11-05 |
| Production | [006 Timesheet and payroll](production/006-timesheet-payroll/README.md) | stage 6 implemented 2026-11-05 |
| Production | [007 Reports and overview](production/007-workshop-reports/README.md) | stage 7 implemented 2026-11-05 |
| Production | [008 Archive and cutover](production/008-workshop-archive/README.md) | stage 8 implemented 2026-11-05 |
| Production | [011 Stage conveyor, sorting and item lines of «Виробничі завдання»](production/011-order-conveyor/README.md) | implemented 2026-11-11 |
| Production | [012 Fabric, work, print and history of a task (client corrections 13.12)](production/012-task-fabric-work-print/README.md) | implemented 2026-12-14 |
| Warehouse | [001 «Склад тканин» as its own module](warehouse/001-warehouse-module/README.md) | stage 1 (module, data move) implemented 2026-11-11 |
| Warehouse | [002 Ledger rules, «Рух тканини», «Залишки», «Початкові залишки»](warehouse/002-ledger-rules/README.md) | stage 2 implemented 2026-11-11 |
| Warehouse | [003 Edit, void and restore of movements](warehouse/003-movement-revisions/README.md) | stage 3 implemented 2026-11-11 |
| Warehouse | [004 Issue by actual cutting](warehouse/004-issue-by-cutting/README.md) | stage 4 implemented 2026-11-11 |
| Warehouse | [005 The four stock reports](warehouse/005-reports/README.md) | stage 5 implemented 2026-11-11 |
| Warehouse | [006 «Перенесення з v133»](warehouse/006-v133-transfer/README.md) | stage 6 implemented 2026-11-11 |
| Warehouse | [007 «Рух тканини» search, period, kind chips, pair balance](warehouse/007-movement-journal/README.md) | implemented 2026-11-12 |
| Warehouse | [008 «Залишки» booking, free metres, latest movement](warehouse/008-stock-booking-columns/README.md) | implemented 2026-11-12 |
| Warehouse | [009 «Що замовити» due dates and supplier](warehouse/009-to-order-dates/README.md) | implemented 2026-11-12 |
| Warehouse | [010 «Звіти» periods and the split of issues](warehouse/010-report-periods/README.md) | implemented 2026-11-12 |
| Warehouse | [011 «Фактична витрата» of a task item](warehouse/011-actual-usage/README.md) | implemented 2026-12-21 |
| Ai | [001 «Налаштування ШІ»](ai/001-ai-settings/README.md) | implemented 2026-11-05 |
| Accounting | [001 «Бухгалтерія»](accounting/001-finance/README.md) | stages 1–3 implemented 2026-11-05 |
| Accounting | [002 Client debts from the start date (REC-001)](accounting/002-customer-receivables-start/README.md) | implemented 2026-12-20; Admin in brevi-web |
| Purchasing | [001 «Рахунки на закупку»](purchasing/001-purchase-invoices/README.md) | stages 1–3 implemented 2026-11-05 |
| Reminders | [001 Telegram deadline reminders](reminders/001-telegram-reminders/README.md) | implemented and locally verified 2026-11-01; not deployed |
| ActivityLog | [001 «Журнал дій»: who created, changed or deleted what (ACT-001)](activity-log/001-staff-activity-log/README.md) | implemented 2026-11-16 ([audit](activity-log/001-staff-activity-log/audit.md)) |
| Telephony | [001 «Дзвінки Binotel»: call history in the client card](telephony/001-binotel-call-history/README.md) | backend implemented 2026-12-13 |
| Correspondence | [001 «Листування»: Gmail letters in client and lead cards (MAIL-001)](correspondence/001-client-lead-letters/README.md) | implemented 2026-12-30; mailboxes are connected by their owners |
| Shipping | [001 «Відправки»: delivery addresses and Nova Poshta waybills in the client card](shipping/001-customer-shipments/README.md) | backend implemented 2026-12-19 |
| Deals | [001 «Угоди»: deals kept in Brevi, filled from KeepinCRM](deals/001-deals-from-keepincrm/README.md) | backend implemented 2026-12-09 |
| Deals | [002 «Угоди»: create and edit deals in Brevi](deals/002-deal-create-edit/README.md) | implemented 2026-12-13 |
| Deals | [003 «Угоди»: retro bonus, stage list, responsible employee, delete](deals/003-deal-retro-bonus-stages-staff-delete/README.md) | implemented 2026-12-14 |
| Deals | [004 Prepayment day and «Продажі за місяць»](deals/004-deal-prepayment-month-sales/README.md) | implemented 2026-12-30 |
| ManagerPayroll | [001 «Зарплата менеджерів»](manager-payroll/001-manager-payroll/README.md) | implemented 2026-12-30 |
| Scheduling | [001 «Фонові задачі»: one scheduler, schedules in the database](scheduling/001-background-tasks/README.md) | in progress 2026-11-14 |
| Identity | [001 Cookie sign-in like Kedr](identity/001-cookie-sign-in/README.md) | implemented 2026-11-03; not deployed |
| Identity | [002 «Права доступу» (ACC-001)](identity/002-access-rights/README.md) | implemented 2026-11-08 |
| Identity | [003 Role «SEO-фахівець» and «Робочі столи» (DESK-001)](identity/003-role-desks/README.md) | implemented 2026-11-11 |
| Identity | [004 Personal access tokens for the admin CLI (CLI-001)](identity/004-cli-access-tokens/README.md) | accepted 2026-12-15; stage 1 not started |
| Platform | [001 module schemas](platform/001-module-schemas/README.md)                                              | implementation                                                                                                     |
| Platform | [003 Transactional outbox](platform/003-transactional-outbox/README.md) | implemented 2026-11-14; Cloud Scheduler job pending |
| Platform | [004 Request tracing and log correlation](platform/004-request-tracing/README.md) | implemented 2026-11-16; Google Cloud setup by the owner pending |
| Platform | [005 Read cache (HybridCache)](platform/005-read-cache/README.md) | implemented 2026-11-18 |
| Platform | [006 MCP server (plan)](platform/006-mcp-server/README.md) | planned, not started |

When a specification's status changes, update its row here in the same change.

Every non-trivial change starts here before implementation.

For a new or changed specification, use `$backend-feature-spec` and the [delivery rules](../standards/delivery-rules.md). The structure below defines where BreviERP project specifications belong; add specific documents according to the feature's content.

For shared business terms Product, Sewing, and PPE, use the [glossary](../../product/glossary.md) instead of creating new definitions in each specification.

## Structure

```text
docs/sdd/specs/
  <module>/
    <NNN>-<feature-slug>/
      README.md                    orchestration feature
      requirements/                behavior and rules
      design/                      backend decisions
      data-model.md                data model
      contracts/                   API/integration contracts
      traceability.md              scenario, task, and evidence links
      tasks/                       AI phases and atomic tasks
      checklist/                   quality gates
```

Use the module folder, for example `catalog`, `reference`, `identity`, `accounting`, `crm`, `reminders`, `platform`, or `cross-module`. Feature and phase names must be lowercase kebab-case.

Gradually migrate existing specifications to this structure: preserve completed task IDs and verification history unless the user requests a complete feature redesign. For data or schema migrations, explicitly describe the baseline and rollback in `design/`; put rollout and verification in `tasks/`. Keep machine-readable public API contracts in [`docs/sdd/contracts/`](../contracts/README.md). Link to architecture and standards instead of copying them.

## Lifecycle

Draft → accepted → in progress → verified → complete.

Implementation must not silently diverge from an accepted specification. If that happens, add a dated change entry with the reason, boundary impact, and new verification.

- [Platform: temporary anonymous API access](platform/002-temporary-anonymous-api/README.md) — history; removed by [identity 001](identity/001-cookie-sign-in/README.md).
