# BreviERP Database Map

**Reviewed:** 2026-10-21 against EF Core `DbContext`, configurations, and snapshots in `src/`. This describes the model structure in the repository; it does not confirm that migrations have been applied in any particular environment. `catalog`, `reference`, `identity`, `accounting`, and `public` are schemas in **one** PostgreSQL database.

```text
BreviERP PostgreSQL
├── catalog / CatalogDbContext — 18 tables
│   ├── Products                       # Sewing and PPE products
│   ├── ProductCatalogProfiles         # activity/season/source review and PPE offers
│   ├── SewingPricingSettingsVersions # immutable effective pricing settings and source evidence
│   ├── SewingArticles                # sale SKUs per sewing model
│   ├── SewingMaterialLines           # shared and Article-specific material norms
│   ├── SewingOperationLines          # individual shared operation occurrences
│   ├── ProductCategories              # category tree
│   ├── ProductCategoryLinks           # product categories
│   ├── ProductPhotos                  # product photos
│   ├── MediaFiles                     # legacy copy, no longer mapped; photos live in media.Files
│   ├── ProductInformationBlocks       # text blocks
│   ├── ProductCharacteristicTables    # characteristic tables
│   ├── ProductCharacteristicRows      # characteristic rows
│   ├── SewingProductDetails           # sewing product details
│   ├── PpeProductDetails              # PPE product details
│   ├── PpePriceSources                # «Імпорт цін» discount and supplier per source
│   ├── PpePriceImportRuns             # «Імпорт цін» applied runs with problems
│   ├── SewingProductFabrics           # product fabrics
│   ├── SewingProductAccessories       # product accessories
│   └── SewingProductOperations        # sewing operations
├── reference / ReferenceDbContext — 7 tables
│   ├── PricingInputVersions           # effective material/OtherCost costs and operation norms
│   ├── FabricsReference               # fabrics
│   ├── GarmentAccessoriesReference    # garment accessories
│   ├── GarmentParts                   # garment parts
│   ├── GarmentPartOperations          # operations on garment parts
│   ├── PricingParameters              # «Параметри ціноутворення»: sheet «Налаштування цін», left table
│   └── PpeMarkupRules                 # PPE markup rules: right table of the same sheet
├── counterparties / CounterpartiesDbContext — 10 tables + own history
│   ├── Customers                      # clients («Клієнти»)
│   ├── CustomerContacts               # client contacts
│   ├── ContactChannels                # contact emails and phones
│   ├── CustomerExternalIdentities     # KeepinCRM and other source ids
│   ├── CustomerNotes                  # «Нотатки» of the card
│   ├── CustomerChanges                # «Історія змін» of the card
│   ├── CustomerFiles                  # «Файли» of the card (bytes on the CDN)
│   ├── CustomerLegalEntities          # legal entities of the card (CP-004)
│   ├── CustomerAliases                # alternative names of the card (CP-004)
│   ├── MutationRequests               # client write replay and audit (requestId)
│   ├── Suppliers                      # suppliers («Постачальники»)
│   └── OutboxMessages                 # events for «Журнал дій»
├── identity / AppIdentityDbContext — 9 tables
│   ├── AspNetUsers                    # users
│   ├── AspNetRoles                    # roles
│   ├── AspNetUserRoles                # role assignments
│   ├── AspNetUserClaims               # user claims
│   ├── AspNetRoleClaims               # role claims
│   ├── AspNetUserLogins               # external logins
│   ├── AspNetUserTokens               # tokens
│   ├── DataProtectionKeys            # keys that sign the session cookie
│   └── role_access                   # «Права доступу»: saved rights per role
├── accounting / AccountingDbContext — 9 tables + own history
│   ├── Accounts                       # «Рахунки і каси» with the balance on 01.10
│   ├── Categories                     # «Категорії»: two levels per area and direction
│   ├── Transactions                   # «Операції» with the counterparty kind and id
│   ├── Transfers                      # «Перекази» between own accounts
│   ├── Counterparties                 # finance counterparties («Фінансові»)
│   ├── Attachments                    # files of operations in the private bucket
│   ├── BankStatements                 # «Виписки банку»: uploaded statements
│   ├── BankStatementLines             # their lines with what was recognised and chosen
│   └── AuditEntries                   # change log with JSON snapshots
├── activity_log / ActivityLogDbContext — 1 table + own history
│   └── ActivityEntries                # «Журнал дій»: who created, changed or deleted what, from every module
├── scheduling / SchedulingDbContext — 2 tables + own history
│   ├── ScheduledTasks                 # «Фонові задачі»: schedule, next run, last success and failure
│   └── ScheduledTaskRuns              # run history, kept 90 days
├── deals / DealsDbContext — 3 tables + own history
│   ├── Deals                          # «Угоди»: client, responsible, stage, total, retro bonus; request key; KeepinCRM id; deleted
│   ├── DealLines                      # lines of a deal in order
│   └── DealStages                     # «Етапи угод»: the stage list in order
├── telephony / TelephonyDbContext — 3 tables + own history
│   ├── Calls                          # «Дзвінки»: Binotel calls, matched to clients by phone
│   ├── InternalLines                  # internal number → manager
│   └── CallSyncs                      # where «Дзвінки Binotel» stopped
├── correspondence / CorrespondenceDbContext — 5 tables + outbox + own history
│   ├── Mailboxes                      # work Gmail of a manager: encrypted token, how far it is read
│   ├── Letters                        # «Листування»: one row per letter, a person's choice of card
│   ├── LetterAddresses                # participants; cards are found by the counterparts
│   ├── LetterAttachments              # list of files (the files stay in Gmail)
│   └── LetterCopies                   # the letter in each mailbox
├── shipping / ShippingDbContext — 4 tables + outbox + own history
│   ├── AddressBooks                   # «Відправки»: one per client
│   ├── DeliveryAddresses              # client's delivery addresses, one default
│   ├── Shipments                      # Nova Poshta waybills with an address copy and status
│   └── TrackingSyncs                  # last run of «Статуси Нової пошти»
├── manager_payroll / ManagerPayrollDbContext — 5 tables + outbox + own history
│   ├── Months                         # «Зарплата менеджерів»: a month and its working days
│   ├── Salaries                       # days worked, one row per manager of a month
│   ├── Payouts                        # a paid salary as it was counted
│   ├── PayoutDeals                    # its deals; a deal is paid once
│   └── Rates                          # percent and fixed part from a month on
├── media / MediaDbContext — 2 tables + own history
│   ├── Folders                        # photo folder tree
│   └── Files                          # photos on the CDN
├── production / ProductionDbContext — 18 tables + own history
│   ├── Employees                      # workers of the workshop
│   ├── FabricNorms                    # fabric per item of a sewing model
│   ├── Orders                         # «Виробничі завдання» from КП
│   ├── Items                          # positions of an order with their snapshot
│   ├── OrderChanges                   # «Історія змін» of an order
│   ├── Work                           # «Журнал робіт»: pieces sewn or cut
│   ├── ForecastQueues                 # saved order of «Прогноз пошиття»
│   ├── TimeEntries, TimeChanges       # «Робочий час» and its history
│   ├── PayrollMonths, PayrollRoles    # «Зарплата»: month, embroidery, closing; master and chief
│   └── PayrollPayments, PayrollAdjustments, PayrollIssued  # payments, adjustments, «Видано»
├── ai / AiDbContext — 3 tables + own history
│   ├── Settings                       # «Налаштування ШІ»: encrypted OpenAI key, models, prices, limit
│   ├── UsageMonths                    # requests, tokens and cost per month
│   └── Prompts                        # the admin's extra rules per request kind
├── purchasing / PurchasingDbContext — 9 tables + own history
│   ├── Messages                       # «Рахунки на закупку»: one Telegram message
│   ├── SourceRows                     # one UID of the sheet «финансы»
│   ├── SourceRevisions                # raw history of a row
│   ├── MessageFiles                   # links to original invoices
│   ├── ReviewChanges                  # history of the supplier link and note
│   ├── CheckedDocuments               # checked facts of one original
│   ├── CheckedDocumentHistory         # replaced facts
│   ├── RecognitionAttempts            # each «Розпізнати» with its problems
│   └── SyncStates                     # last sheet sync
├── warehouse / WarehouseDbContext — 4 tables + own history
│   ├── FabricStocks                   # «Склад тканин»: fabric + colour balance
│   ├── FabricMovements                # every change of a balance
│   ├── FabricIssues                   # «Видача» packages to order items
│   └── FabricIssueLines               # lines of a package with plan coverage
├── content / ContentDbContext — 10 tables + own history
│   ├── ProductPages                   # site page of a Catalog product: mark, address, revision
│   ├── ProductPageTexts               # its texts in one language (uk, ru)
│   ├── SiteCategories                 # category tree of the site (two levels)
│   ├── SiteCategoryTexts              # name, SEO and text of a category in one language
│   ├── SiteCategoryProducts           # products of a category
│   ├── Articles                       # site article: address, date, mark, cover photo id
│   ├── ArticleTexts                   # title, excerpt, SEO and body of an article in one language
│   ├── SiteRedirects                  # 301 redirects of the site: old address → new page
│   ├── SiteSeoSettings                # one row: analytics ids, verification codes, sharing picture
│   ├── SitePages                      # search texts, main text and FAQ of a fixed site page (uk, ru)
│   ├── SiteCompany                    # one row: company phone, email, address, hours, managers, bank details, links
│   └── SiteGalleries                  # rows works and certificates: site pictures in order with their texts
├── reminders / RemindersDbContext — 6 tables + own history
│   ├── Tasks                          # reminder tasks and schedule
│   ├── Occurrences                    # one period per task: deadline, status, who closed
│   ├── OccurrenceActions              # done / postponed / reopened journal
│   ├── Chats                          # Telegram chats and approval
│   ├── SentMessages                   # cards sent per period and day
│   └── NonWorkingDays                 # extra days off
├── imports / CatalogImportDbContext — 2 job-owned tables
│   ├── CatalogImportBatches           # snapshot, report, checksum
│   └── CatalogSourceMappings          # source-to-Brevi identity mapping
└── public — operational infrastructure
    └── __EFMigrationsHistory          # EF migration history, per project design
```

## Open Only the Required Module

| Schema and owner | Details |
| --- | --- |
| `catalog` / Catalog | [Catalog tables, PKs, and FKs](catalog.md) |
| `reference` / Reference | [Reference tables, PKs, and FKs](reference.md) |
| `counterparties` / Counterparties | [Clients and suppliers](counterparties.md) |
| `identity` / Identity | [Identity tables, PKs, and FKs](identity.md) |
| `accounting` / Accounting | [«Бухгалтерія» accounts, categories, operations, transfers, counterparties, change log](accounting.md) |
| `ai` / Ai | [AI settings](ai.md) |
| `purchasing` / Purchasing | [Purchase invoice register](purchasing.md) |
| `content` / Content | [Site pages of products, site categories, articles, redirects, SEO settings](content.md) |
| `warehouse` / Warehouse | [«Склад тканин»: lines, movements, issues](warehouse.md) |
| `deals` / Deals | [«Угоди» and their lines](deals.md) |
| `telephony` / Telephony | [Binotel calls, internal numbers, sync state](telephony.md) |
| `correspondence` / Correspondence | [Mailboxes, letters, their addresses, files and copies](correspondence.md) |
| `shipping` / Shipping | [Delivery addresses, Nova Poshta waybills, status task state](shipping.md) |
| `manager_payroll` / ManagerPayroll | [Managers' salary months, payouts, rates](manager-payroll.md) |

The module documents cover 28 business and Identity model tables; the [module schema decision](../../specs/platform/001-module-schemas/README.md) describes the operational migration history. Schema `counterparties` holds the client and supplier tables ([Counterparties](counterparties.md)); schema `crm` holds the КП, task, lead and site-request tables ([Crm](crm.md)); CP-001 release 2 dropped the old client tables of `crm` and `reference."Suppliers"`. The earlier counts/tree above are the historical 2026-10-21 snapshot, not a current total. Module documents explain cross-module IDs without physical FKs. After a schema change, update only the affected module and this tree if the table list or placement changed.
