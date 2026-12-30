# C4 diagrams

**Checked against code:** 2026-12-17 (`src/`, `.github/workflows/deploy-cloudrun.yml`, `Host.Api/appsettings.json`, project references, brevi-web `apps/`).

Three levels of the [C4 model](https://c4model.com): who uses Brevi and what it talks to (context), which deployable parts it has (containers), and which modules are inside the API (components). The diagrams are Mermaid and render on GitHub. Why each part looks the way it does is in the [ADRs](../decisions/README.md).

Update a diagram in the same change that adds or removes a module, a host, a deployable app, an external system, or a connection between them.

## Level 1: System context

```mermaid
flowchart TB
    client["<b>Client</b><br/>[Person]<br/>Company that orders workwear or PPE"]
    staff["<b>Staff</b><br/>[Person]<br/>Director, managers, accountant,<br/>workshop chief, SEO"]
    agent["<b>Terminal agent</b><br/>[Software, on the owner's computer]<br/>Claude Code or Codex with the brevi CLI"]

    brevi["<b>Brevi ERP</b><br/>[Software system]<br/>Pricing, КП, CRM, production, warehouse,<br/>accounting, public site"]

    keepin["<b>KeepinCRM</b><br/>[External, temporary]<br/>Clients, suppliers, deals, leads, tasks"]
    sheets["<b>Google Sheets</b><br/>[External]<br/>«финансы», «Лиды Brevi»"]
    suppliers["<b>Supplier sites</b><br/>[External]<br/>PPE price lists"]
    telegram["<b>Telegram</b><br/>[External]<br/>Existing bot and staff group"]
    binotel["<b>Binotel</b><br/>[External]<br/>Client's telephony: calls and recordings"]
    novaposhta["<b>Nova Poshta</b><br/>[External]<br/>Parcel delivery: waybill statuses"]
    gmail["<b>Gmail</b><br/>[External]<br/>Staff send КП;<br/>managers' letters are read"]
    openai["<b>OpenAI</b><br/>[External]<br/>Reads invoices"]
    cdn["<b>CDN brevi-media.cdn.express</b><br/>[External, adm.tools]<br/>Photos"]

    client -->|"Reads the site, sends a request, phones"| brevi
    staff -->|"Works in the admin"| brevi
    staff -->|"Asks in plain words"| agent
    agent -->|"Calls the API with the person's access token (ADR-0026)"| brevi
    brevi -->|"Imports clients, suppliers, deals, leads and tasks (one run at a time, until switched off)"| keepin
    brevi -->|"Imports invoices and leads"| sheets
    brevi -->|"Imports prices"| suppliers
    brevi -->|"Reminders, orders, site requests"| telegram
    brevi -->|"Sends КП; reads letters of connected mailboxes"| gmail
    binotel -->|"Finished calls (webhook)"| brevi
    brevi -->|"Reads call history and recording links"| binotel
    brevi -->|"Reads waybill statuses (API 2.0)"| novaposhta
    brevi -->|"Extracts invoice data"| openai
    brevi -->|"Stores photos"| cdn
```

## Level 2: Containers

```mermaid
flowchart TB
    client["<b>Client</b><br/>[Person]"]
    staff["<b>Staff</b><br/>[Person]"]
    cli["<b>brevi CLI + agent</b><br/>[Node TypeScript, brevi-web apps/brevi-cli]<br/>Claude Code or Codex in a terminal"]

    subgraph cf["Cloudflare"]
        site["<b>Public site «Строчка»</b><br/>[Next.js on Workers]<br/>brevi.com.ua, server-rendered, SEO"]
        admin["<b>Admin «Цех»</b><br/>[React SPA on Cloudflare Pages]<br/>office.brevi.com.ua, noindex, cookie session"]
        proxy["<b>API proxy</b><br/>[Cloudflare Worker]<br/>api.brevi.com.ua"]
    end

    subgraph gcp["Google Cloud, project brevistoreapi (europe-central2)"]
        api["<b>Host.Api</b><br/>[ASP.NET Core, Cloud Run brevierp-api]<br/>Minimal API of all modules"]
        seed["<b>Host.Seed</b><br/>[.NET console, Cloud Run Jobs]<br/>brevierp-seed: migrations;<br/>brevierp-tasks: background tasks"]
        tick["<b>brevierp-tick</b><br/>[Cloud Scheduler]<br/>Every 5 minutes, OIDC"]
        db[("<b>PostgreSQL</b><br/>[Database]<br/>One schema per module")]
        bucket["<b>Cloud Storage</b><br/>Accounting files"]
        secrets["<b>Secret Manager</b>"]
        observability["<b>Cloud Logging + Cloud Trace</b><br/>JSON logs with trace id, OTLP traces"]
    end

    ext["<b>External systems</b><br/>KeepinCRM, Binotel, Google Sheets, supplier sites,<br/>Telegram, Gmail, OpenAI, CDN"]

    client --> site
    staff --> admin
    site -->|"Reads products, pages; sends requests (HTTPS, OpenAPI)"| proxy
    admin -->|"JSON + cookie + CSRF"| proxy
    staff --> cli
    cli -->|"JSON + Bearer brv_ access token"| proxy
    proxy --> api
    tick -->|"POST /internal/scheduler/tick"| api
    api -->|"Starts brevierp-tasks execution"| seed
    api --> db
    seed --> db
    api --> bucket
    api --> ext
    seed --> ext
    api -.-> secrets
    api -.->|"Console JSON logs; traces (OTLP/HTTP, ADR-0017)"| observability
    seed -.-> secrets
```

Deploy: a merge to `master` of `Weretik/BreviERP` starts GitHub Actions, which signs in without a key, runs `brevierp-seed` and then deploys `brevierp-api` ([ADR-0004](../decisions/0004-keyless-cloud-run-delivery.md), [ADR-0018](../decisions/0018-deploy-on-merge-from-main-repository.md)). The old OpenCart site keeps `brevi.com.ua` until the cutover; it is not drawn.

## Level 3: Components of the backend

```mermaid
flowchart LR
    host["<b>Host.Api / Host.Seed</b><br/>composition only:<br/>Add&lt;Module&gt;Module()"]

    subgraph sales["Selling"]
        catalog["<b>Catalog</b><br/>products, Sewing and PPE pricing"]
        crm["<b>Crm</b><br/>КП, leads, tasks,<br/>site requests, embroidery"]
        counterparties["<b>Counterparties</b><br/>«Контрагенти»: clients<br/>and suppliers"]
        content["<b>Content</b><br/>site pages, categories, articles, SEO"]
        deals["<b>Deals</b><br/>«Угоди» from KeepinCRM"]
        telephony["<b>Telephony</b><br/>«Дзвінки» from Binotel"]
        correspondence["<b>Correspondence</b><br/>«Листування»: letters<br/>from managers' Gmail"]
        shipping["<b>Shipping</b><br/>«Відправки»: addresses,<br/>Nova Poshta waybills"]
        managerpayroll["<b>ManagerPayroll</b><br/>«Зарплата менеджерів»"]
    end

    subgraph make["Making"]
        production["<b>Production</b><br/>workshop orders, work log, payroll"]
        warehouse["<b>Warehouse</b><br/>fabric stock and issues"]
        reference["<b>Reference</b><br/>fabrics, accessories, operations,<br/>pricing parameters"]
    end

    subgraph money["Money"]
        accounting["<b>Accounting</b><br/>accounts, operations, reports"]
        purchasing["<b>Purchasing</b><br/>purchase invoices"]
    end

    subgraph platform["Platform"]
        identity["<b>Identity</b><br/>staff, roles, «Права доступу»,<br/>CLI access tokens"]
        media["<b>Media</b><br/>photo library on the CDN"]
        ai["<b>Ai</b><br/>OpenAI settings and extraction"]
        reminders["<b>Reminders</b><br/>Telegram reminders"]
        scheduling["<b>Scheduling</b><br/>background tasks, tick"]
        activitylog["<b>ActivityLog</b><br/>«Журнал дій»: who did what"]
    end

    bb["<b>BuildingBlocks</b><br/>Result mapping, Mediator behaviors,<br/>outbox, read cache (HybridCache, in memory),<br/>shared primitives"]
    ext["<b>Outside systems</b><br/>KeepinCRM, Binotel, Nova Poshta, Google Sheets, Gmail,<br/>OpenAI, Telegram, CDN adm.tools,<br/>Dropbox, supplier sites, Cloud Run"]

    host --> sales & make & money & platform
    crm --> catalog & reference & media & reminders & counterparties
    production --> catalog & reference & media & reminders & crm & counterparties
    warehouse --> production & reference & counterparties
    purchasing --> ai & accounting & counterparties
    content --> catalog & reference & media
    deals --> counterparties
    telephony --> counterparties & identity
    correspondence --> counterparties & crm & identity
    shipping --> counterparties
    managerpayroll --> deals & accounting & identity
    catalog --> reference & media & counterparties
    reference --> counterparties
    accounting --> counterparties
    identity --> media & activitylog
    crm & counterparties & production & warehouse & reference & catalog & media & correspondence -. "activity.recorded (outbox)" .-> activitylog
    ext ==>|"ACL Integrations/GoogleSheets"| crm
    crm ==>|"ACL Integrations/Gmail, Pdf"| ext
    ext ==>|"ACL Integrations/KeepinCrm (clients, suppliers)"| counterparties
    ext ==>|"ACL Integrations/KeepinCrm (temporary)"| deals
    ext ==>|"Binotel webhook; ACL Integrations/Binotel"| telephony
    shipping ==>|"ACL Integrations/NovaPoshta"| ext
    ext ==>|"ACL Integrations/Gmail (letters, read-only)"| correspondence
    ext ==>|"ACL Integrations/KeepinCrm (leads, tasks; temporary)"| crm
    ext ==>|"ACL Integrations/PpeSupplierSites, PpeSupplierFiles"| catalog
    ext ==>|"ACL Integrations/GoogleSheets, Dropbox"| purchasing
    ai ==>|"ACL Integrations/OpenAi"| ext
    media ==>|"ACL Integrations/AdmTools"| ext
    reminders ==>|"ACL Integrations/Telegram; Crm and Production post through ITelegramBot"| ext
    scheduling ==>|"Outbox run; ACL Integrations/CloudRun starts brevierp-tasks"| ext
    sales & make & money & platform --> bb
```

This diagram is the context map. A thin arrow from A to B means A's Infrastructure references `B.Contracts` (checked from the `.csproj` files on 2026-12-09); Crm, Production and Warehouse also use `Identity.Contracts` for staff names. The arrows form no cycle ([ADR-0019](../decisions/0019-module-graph-without-cycles.md)): when an upstream module needs something of a downstream one, it declares a port in its own `Contracts` and the downstream module implements it, so the arrow still points downstream. Deals reads clients through `Counterparties.Contracts` `ICustomerDirectory` ([ADR-0022](../decisions/0022-deals-module.md), [ADR-0023](../decisions/0023-counterparties-module.md)); Telephony reads client phones through it and staff through `Identity.Contracts` ([ADR-0025](../decisions/0025-telephony-module.md)); Correspondence finds the card of a letter through `ICustomerEmailDirectory` of `Counterparties.Contracts` and `ILeadEmailDirectory` of `Crm.Contracts` ([ADR-0028](../decisions/0028-correspondence-module.md)). ManagerPayroll reads sales from Deals and managers from Identity, and writes a payout's expense to Accounting from its outbox ([ADR-0029](../decisions/0029-manager-payroll-module.md)). Catalog implements Reference's pricing ports and Media's photo usage, Crm implements Media's photo usage, Production implements Crm's `IQuoteOrderLinks`, Crm implements Counterparties' `ICustomerUsageSource` and Reference its `ISupplierUsageSource` ([ADR-0023](../decisions/0023-counterparties-module.md)), Warehouse implements Production's `IStockFacts`, and Identity implements ActivityLog's `IActivityActorNames` (the names in «Журнал дій»). No module references another module's Application, Domain or Infrastructure, and there are no foreign keys between schemas ([ADR-0001](../decisions/0001-modular-monolith.md), [ADR-0006](../decisions/0006-module-contracts.md)). The exact references are in the [module map](../overview/modules.md). Thick arrows cross the system edge: an anti-corruption layer in the module's `Infrastructure/Integrations/<System>` translates the outside model, (the KeepinCRM readers of Counterparties, Crm and Deals share one page client and one advisory lock in `BuildingBlocks.Infrastructure/KeepinCrm`, so together they stay under KeepinCRM's 100 requests a minute; each keeps its own parser), and messages out go through the outbox, sent by the scheduler tick. The architecture test `Modules_do_not_depend_on_each_other_in_a_cycle` fails on any new cycle.

AI adapters ([ADR-0024](../decisions/0024-ai-adapters-mcp-project-and-model-clients.md)): the outbound side is drawn above (`Ai` calls OpenAI through its `Integrations/OpenAi`, Purchasing reaches it through `Ai.Contracts`). No module has an `Mcp` project yet; the first one adds, in the same change, the AI client (Claude, ChatGPT) as an outside actor that calls `Host.Api` at `/mcp` and the module's `Mcp` component.

## Dynamic: an action reaches «Журнал дій»

How a staff member's change becomes an entry ([ADR-0016](../decisions/0016-domain-events-to-activity-log.md), [ACT-001](../../specs/activity-log/001-staff-activity-log/README.md)).

```mermaid
sequenceDiagram
    actor M as Manager
    participant A as Admin «Цех»
    participant E as Endpoint + handler (source module)
    participant G as Aggregate (Domain)
    participant S as SaveChanges + DomainEventOutboxInterceptor
    participant O as OutboxMessages (source schema)
    participant D as Outbox dispatcher (after the command, then the tick)
    participant H as RecordActivityOutboxHandler (ActivityLog)
    participant L as activity_log.ActivityEntries

    M->>A: changes КП №125
    A->>E: PUT /api/crm/quotes/{id}
    E->>G: quote.Save(...)
    G-->>G: Raise(QuoteChanged)
    E->>S: SaveChangesAsync
    S->>S: module describer → ActivityRecorded + actor
    S->>O: INSERT data + activity.recorded (one transaction)
    E-->>A: 200
    D->>O: takes the unsent message
    D->>H: payload
    H->>L: INSERT once by EventId
    A->>L: «Адміністрування → Журнал дій» (GET /api/activity-log/entries)
```
