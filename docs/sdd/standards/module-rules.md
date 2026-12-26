# Module rules

**Applies to:** every module in `src/Modules`, the hosts in `src/Bootstrapper`, the jobs in `src/Jobs`, and the test projects in `tests`.
**Checked by:** architecture tests in `tests/ArchitectureTests`, migration review, and code audit.

When to create a business module, how it is built, how modules talk to each other, how folders are organized inside it, where its data lives, and how its input is validated. The sections from «Module shape» to «Validation» are shared word for word with KedrStore. General layer rules are in the [backend rules](backend-rules.md); the reason for the Contracts layer is in [ADR-0006](../architecture/decisions/0006-module-contracts.md).

## Owning module first

Every feature belongs to one business module. Before an SDD design, name the owning module from the [module map](../architecture/overview/modules.md) and the data it owns.

- If the feature changes data or rules that an existing module owns, it goes into that module, even when it is large.
- If the feature introduces a new business capability whose data no existing module owns and whose rules do not depend on another module's internals (for example articles and static site pages next to a catalog), propose a new module in the SDD instead of growing an unrelated one. Example: content pages belong in a `Content` module, not in `Catalog`.
- A new module is an architecture decision: record it in the SDD design with the owned data, the public contract other modules may use, and the alternatives considered (extend an existing module or create a new one). The user accepts it before implementation.
- Do not split a capability into a separate module only because it has many files; size is a reason to split folders inside the module.

## Solution root

```text
<Solution>.sln
├── Directory.Build.props      settings shared by every project: TargetFramework, Nullable, ImplicitUsings, analyzers
├── Directory.Packages.props   central package management: every NuGet version, ManagePackageVersionsCentrally=true
├── global.json                SDK version
├── src/                       Bootstrapper/, BuildingBlocks/, Modules/<Module>/, Jobs/<Job>/
├── tests/                     UnitTests/, IntegrationTests/, ArchitectureTests/
├── tools/                     scripts the team runs by hand
└── docs/
```

- A `.csproj` holds only what is specific to that project: its SDK, references, and `<PackageReference Include="..." />` without `Version`. Settings that every project shares go into `Directory.Build.props`; package versions go only into `Directory.Packages.props`, so one package has one version in the whole solution.
- Every project lives under `src/` or `tests/`, and the solution folders mirror its disk folders (without the project's own folder): `src/Jobs/CatalogImport/CatalogImport.csproj` sits in `src/Jobs`, `src/Modules/Catalog/Catalog.Api/Catalog.Api/Catalog.Api.csproj` in `src/Modules/Catalog`, never in a solution folder at the root, so the IDE shows no layer outside `src` (`tests/ArchitectureTests/Folders/SolutionFoldersTests.cs`).
- Dockerfiles that restore before copying the sources copy `Directory.Build.props`, `Directory.Packages.props`, and `global.json` together with the project files.
- No other files at the root besides the solution, these props files, repository configuration (`.editorconfig`, `.gitignore`, `.gitattributes`, `.config/`), `README.md`, `AGENTS.md`, `CLAUDE.md`, and the license.

**BreviERP:** `Directory.Build.props` sets `net10.0`, `Nullable` and `ImplicitUsings` for all 72 projects; `Directory.Packages.props` holds the 54 package versions (`SkiaSharp` was on two versions, now one, 4.154.0, the one the API already ran); `global.json` pins SDK 10.0.1xx. `tests/ArchitectureTests/Folders/SolutionRootTests.cs` keeps it so.

## Module shape

Every business module has the same five projects, plus an optional sixth, `<Module>.Mcp`, when the module offers tools to AI clients ([AI adapters](#ai-adapters-inbound-and-outbound)). The host only registers modules; it holds no business code.

| Project | Owns | References |
| --- | --- | --- |
| `<Module>.Domain` | Aggregates, entities, value objects, domain errors and events, invariants | `BuildingBlocks.Domain` only |
| `<Module>.Application` | Commands, queries, handlers, FluentValidation validators, ports for persistence and integrations | `<Module>.Domain`, `<Module>.Contracts`, `BuildingBlocks.Application`, other modules' `Contracts` only |
| `<Module>.Infrastructure` | `DbContext`, entity configurations, migrations, repositories, external clients, implementations of the module's own `Contracts` | `<Module>.Application`, `<Module>.Domain`, `BuildingBlocks.Infrastructure`, other modules' `Contracts` only |
| `<Module>.Api` | Thin Minimal API endpoints that map the HTTP request to one Mediator command or query and the result to HTTP; the `Add<Module>Module()` registration and `Map<Module>Endpoints()` | `<Module>.Application`, `<Module>.Infrastructure` (registration only), `BuildingBlocks.Api`, other modules' `Contracts` only (for example access policy names) |
| `<Module>.Contracts` | What other modules may use: read and command interfaces, their DTOs, integration events, shared constants | no project of this or another module; only base packages such as `Ardalis.Result` |
| `<Module>.Mcp` (optional) | MCP tools for AI clients: thin adapters that map tool arguments to one Mediator command or query and the result to a tool result; `Add<Module>Mcp()` | `<Module>.Application`, `<Module>.Contracts`, other modules' `Contracts` only, `BuildingBlocks.Api`, the MCP SDK |
| Host | `Program.cs`, configuration, middleware, the list of modules | each module's `Api` (and `Infrastructure` for job or seed hosts) |

- Scaffold projects with the .NET CLI (`dotnet new classlib`, `dotnet sln add`, `dotnet add reference`) and match the existing modules' folder layout and project settings instead of writing project files by hand.
- Create `<Module>.Contracts` together with the module, even while it is empty: it is the only place another module may look at.
- Register the module in the host with one call, `Add<Module>Module(configuration)`, defined in `<Module>.Api/DependencyInjection/`. It registers the module's Application, Infrastructure, and Contracts implementations, and its MCP tools when it has an `Mcp` project; `Map<Module>Endpoints()` maps its endpoint groups. Endpoints and request models never use Infrastructure types.
- **Ports and DI, one chain.** Application declares what it needs as interfaces in `Application/Abstractions/` (`IOrderRepository`, `IUnitOfWork`, `IOneCClient`; for time use .NET `TimeProvider`). Infrastructure implements them (`Persistence/` for the `DbContext` and repositories, `Integrations/<System>/` for a client and its options) and binds them in one public entry point, `Add<Module>Infrastructure(configuration)`, in `Infrastructure/DependencyInjection/`. `Add<Module>Module(configuration)` in the Api calls it plus the Application registration (validators). The host's `Program.cs` calls only `Add<Module>Module(...)` for each module. Infrastructure has no other public `Add*` method: a job host and a test call the same entry point (`ModuleCompositionTests`). `Host.Api` holds only composition, `Program.cs` and `DependencyInjection/`: HTTP pieces of one module (Identity's access policies and CSRF middleware) live in that module's Api, shared ones (trusted proxy client IP) in `BuildingBlocks.Api`.
- **Lifetimes.** A Singleton (and any `BackgroundService` or `IHostedService`, which are Singletons) never takes a Scoped service such as a `DbContext`, a repository, or the current user in its constructor; it takes `IServiceScopeFactory` and creates a scope per operation (`using var scope = scopeFactory.CreateScope();`). Every host turns on `ValidateScopes` and `ValidateOnBuild` in every environment (`builder.Host.UseDefaultServiceProvider(...)` or `ConfigureContainer(new DefaultServiceProviderFactory(...))`), and a test builds each host's container in Production mode, so a captive dependency or a missing registration fails at startup or in CI, not in production.
- Add the module to the architecture tests so its project references, its isolation, and its folder rules are checked.

## Transactional outbox

A use case that writes data and also has an external side effect (1C or another ERP, Telegram or e-mail, site revalidation, payment or delivery API, CDN upload) or must tell another module about the change does not call the outside world inside or around its transaction. It writes an outbox row in the same transaction (one `SaveChanges` where it can); after the commit the request tries the row once, and a dispatcher retries what is left.

- The outbox table and the dispatcher are shared code in `BuildingBlocks.Infrastructure`; each module owns its rows (in its own schema) and its handlers. Handlers are idempotent: the receiver gets a stable key and ignores a repeat. ([Idempotency rules](idempotency-rules.md) section 3.)
- On a scale-to-zero host such as Cloud Run there is no in-process loop, hosted timer, or Hangfire. One protected internal endpoint per backend (`POST /internal/outbox/dispatch`, OIDC token of the scheduler's service account) is called every minute by one Cloud Scheduler job; it returns at once when nothing is due. No message bus or MassTransit.
- A failed row stays visible (admin page or log alert) with its last error after the retry limit; nothing is dropped silently.
- Not for work inside one module's transaction, for read-only calls, or when the user must see the external result synchronously.
- The SDD design names the message types, payload, handler, idempotency key, and retry limit. Details: the `backend-feature-spec` skill reference `references/transactional-outbox.md`.

**BreviERP today:** shared outbox in `BuildingBlocks.Application/Outbox` and `BuildingBlocks.Infrastructure/Outbox` (`modelBuilder.AddOutbox()`, `AddOutbox<TContext>()`, `AddOutboxHandler<T>()`; a row that gives up is reported once through every `IOutboxFailureNotifier`, today a Telegram post from Reminders), endpoint in `BuildingBlocks.Api/Outbox` ([PLT-003](../specs/platform/003-transactional-outbox/README.md), [runbook](../operations/jobs/outbox.md)). Consumers: site request Telegram post (Crm), «Надіслати в цех» (Production), «Параметри ціноутворення» → Catalog (Reference). Left outside on purpose, with the reason in PLT-003: `SendQuote` (Gmail, the manager waits for the answer), CDN uploads (the caller needs the URL), test messages, and scheduled runs that re-read their source (reminders, `brevierp-sync`).

## Caching reads

Cache a read only when it is expensive or needed on every request, the same for every caller, and may be a little stale; write why, its lifetime, its tag and the commands that drop it into its spec ([ADR-0021](../architecture/decisions/0021-read-cache-hybridcache.md), [read cache](../features/platform/read-cache.md)). Use the `IReadCache` port with a `ReadCacheEntry`; never `IMemoryCache`, `IDistributedCache` or `HybridCache` outside `BuildingBlocks.Infrastructure/Caching` (`ArchitectureTests/Caching`). Cache only sealed immutable read models marked `[ImmutableObject(true)]`, built from entities by the query and holding no entity or aggregate (`CachedReadModelTests`; immutable domain values such as records, enums and typed ids are allowed); never money, stock, orders, prices or pricing inputs. A command that changes cached data implements `IInvalidatesReadCache`; every Content command drops `PublicSiteCache.Tag`. Invalidation reaches only the instance that ran the command, so lifetimes stay short.

## AI adapters: inbound and outbound

An AI feature reaches a module from two sides, and each side has a fixed place ([ADR-0024](../architecture/decisions/0024-ai-adapters-mcp-project-and-model-clients.md)). The direction decides the layer, as for any adapter.

| Direction | Who calls whom | Where it lives | Example |
| --- | --- | --- | --- |
| Inbound | An AI client (Claude, ChatGPT, an IDE, another agent) calls the application through the Model Context Protocol (MCP) | `<Module>.Mcp`, the module's optional sixth project | a tool `get_order_status` that sends `GetOrderStatusQuery` |
| Outbound | The application calls a model | the client (`IChatClient`, a provider SDK) in `<Module>.Infrastructure/Integrations/<Provider>/`, behind a port in `<Module>.Application/Abstractions/` | reading a supplier invoice, an order draft from free text |

- **An MCP server is an inbound adapter, not infrastructure.** It does for AI clients what an endpoint does for HTTP. A module that offers tools gets `<Module>.Mcp`; a module without tools has no such project.
- **References.** `<Module>.Mcp` references only its own `Application` and `Contracts`, other modules' `Contracts` (for example `Identity.Contracts` for the current user and policy names), `BuildingBlocks.Api` and the MCP SDK (`ModelContextProtocol.AspNetCore`). Never its own `Domain` or `Infrastructure`, another module's `Mcp`, or a host. Only the module's own `Api` references `<Module>.Mcp`, to register it.
- **A tool is a thin adapter:** arguments → one command or query → `ISender` → tool result through the shared `Result` mapping. No business rule, validation, query, or `try`/`catch` in it; FluentValidation and the rules run in the use case exactly as for an endpoint. Tool classes are grouped by feature (`Tools/<Feature>/<Feature>Tools.cs`) under the folder axiom. Every tool has a `Description` written for the model and a `snake_case` name; a read tool is marked read-only; a write tool makes a draft or a reversible change that a person confirms; a delete tool needs its own decision in the feature spec.
- **Registration.** `Add<Module>Mcp()` in `<Module>.Mcp` registers its tool classes, and `Add<Module>Module()` calls it. The host maps one endpoint, `/mcp`, through the shared setup in `BuildingBlocks.Api/Mcp/` (Streamable HTTP, stateless, a call filter that logs every call, `Result` to tool result, the MCP rate limit policy, the authorization policy) and keeps no list of tools: removing a module, or its `Mcp` reference, removes its tools.
- **Who is calling.** Tools run with the signed-in user's permissions, never a service account; the user or company never comes as an argument from the model. A remote server for claude.ai, Claude Desktop, the Claude mobile app or ChatGPT connectors needs OAuth 2.1, so the application's own identity module is the authorization server: protected resource metadata (RFC 9728) and authorization server metadata, dynamic client registration (RFC 7591) with redirect hosts on an allowlist, authorization code with PKCE `S256` only, public clients only, and a one-time code that is short-lived, hashed and bound to the client, redirect URI, PKCE challenge and user. The access token is an ordinary session of that user: the same lifetime, permissions and revocation as a browser sign-in. The OAuth endpoints are anonymous by design, use the sign-in rate limit policy, and are listed in the anonymous-endpoint tests. An outside identity provider needs its own ADR.
- **Outbound: a port, then a client.** Application declares the port with the module's own types; the client and its options live in `Integrations/<Provider>/` of the module's Infrastructure, or in `BuildingBlocks.Integrations.<Provider>` when several modules use one provider. When the provider needs data of its own (settings, prompts, monthly usage and a budget), it is a module whose `Contracts` expose the port. Tools that the application gives a model (`AIFunction`) wrap the module's use cases the same way MCP tools do: one command or query each, no rule of their own.
- **SDK boundary.** Only `*.Mcp` projects and `BuildingBlocks.Api` reference the MCP SDK; only Infrastructure and `BuildingBlocks.Integrations.*` projects reference model packages (`Microsoft.Extensions.AI*`, `Microsoft.Agents.AI*`, `Microsoft.SemanticKernel*`, `OpenAI`, `Azure.AI.OpenAI`, `Anthropic*`, `Google.GenAI`).
- **Checked by** `tests/ArchitectureTests/Modules/AiAdapters/` (the references and SDK boundaries above). The first module with tools adds, in the same change, tests that every tool has a description and a `snake_case` name and that no tool deletes without a recorded decision, the MCP rate limit policy to the rate limit coverage test, and the OAuth endpoints to the anonymous-endpoint list. The AI design of the feature (pattern, evals, prompt injection) follows the `ai-integration` plugin skills.

**BreviERP today:** the outbound side exists. The `Ai` module owns the AI settings, prompts and usage, calls OpenAI from `Ai.Infrastructure/Integrations/OpenAi/` and exposes `IStructuredDataExtractor` in `Ai.Contracts`; Purchasing declares `IPurchaseDocumentRecognizer` in its Application and implements it in `Purchasing.Infrastructure/Adapters/Ai/` over that contract. No module has MCP tools yet.

## Communication between modules

A module never reads another module's database, entities, `DbContext`, repositories, handlers, or Domain types. It uses only the other module's `Contracts` project.

- **Provider.** The module that owns the data publishes what others need in `<Module>.Contracts`: a small interface such as `IProductPriceReader`, the DTOs it returns (plain records, not Domain types), and integration events. The provider implements the interface in its Infrastructure (or Application) and registers it in `Add<Module>Module()`.
- **Consumer.** The module that needs the data references the provider's `Contracts` project from its Application (or Infrastructure, for an adapter) and injects the interface. Its unit tests replace the interface with a fake.
- **Reads** go through a contract interface. **"After X happens"** reactions go through an integration event declared in the provider's `Contracts` and handled in the consumer's Application, so the provider does not know the consumer.
- **Commands** to another module, such as "create a production order", are also a contract interface or an event; never call another module's handler or Mediator request type directly.
- Keep each contract small and named in the provider's words. Change it compatibly: add members or new interfaces instead of changing a shape a consumer already uses.
- The host does not implement cross-module adapters. An adapter that maps a provider's contract into the consumer's own port lives in the consumer's Infrastructure under `Adapters/<Provider>/`.
- **No cycles.** References between modules point one way: the module graph has no cycle, direct (A ↔ B) or longer (A → B → C → A) ([ADR-0019](../architecture/decisions/0019-module-graph-without-cycles.md)). When an upstream module needs something of a downstream one (Media asks which records use a photo, Reference asks whether a product holds a fabric, «Журнал дій» asks for a staff name), the upstream module declares a **port** in its own `Contracts` (`IMediaFileUsageSource`, `IPricingInputUsageSource`, `IActivityActorNames`) and calls every registered implementation through `IEnumerable<T>`; the downstream module implements it in `Infrastructure/Adapters/<Upstream>/` and registers it in its own `Add<Module>Module()`. A reaction that must survive a failure is told from the upstream module's outbox (`IPricingSettingsSubscriber`). `ContractsDependencyTests.Modules_do_not_depend_on_each_other_in_a_cycle` fails on any cycle.

## Folder structure inside a module

Folders follow the business, not the kind of class. The same applies to the whole repository: no dump folders such as `Common/`, `Misc/`, `Helpers/`, `Utils/`, `Temp/`, or `Old/`, and no stray scripts or files at a project root. Do not create layer-wide type folders such as `Entities/`, `Enums/`, `Errors/`, `ValueObjects/`, `Interfaces/`, `DTOs/`, `Models/`, `Services/`, that collect unrelated features; the only type folders are those of one aggregate (Domain) and `Persistence/Configurations/` and `Persistence/Repositories/` of one module's Infrastructure, described below. Namespaces follow folders.

```text
<Module>.Domain/
  <Aggregate>/                     Order.cs, OrderLine.cs, OrderStatus.cs, OrderId.cs, OrderErrors.cs, OrderPlaced.cs
  <Aggregate>/ValueObjects/        when the aggregate has more than six files: ids and value records (OrderId, OrderNumber)
  <Aggregate>/Enums/               its enums (OrderStatus)
  <Aggregate>/Errors/              its <Aggregate>Errors
  <Aggregate>/<Part>/              a sub-concept such as Lines/, Photos/, Rules/ (static rule helpers)
<Module>.Application/
  Abstractions/                    ports: what Application asks from the outside world (IOrderRepository, IUnitOfWork, IClock, ICatalogDbContext)
  Features/<Feature>/
    Commands/<UseCase>/            PlaceOrderCommand.cs, PlaceOrderHandler.cs, PlaceOrderValidator.cs, PlaceOrderResponse.cs
    Queries/<UseCase>/             GetOrderDetailsQuery.cs, GetOrderDetailsHandler.cs, GetOrderDetailsValidator.cs, OrderDetailsDto.cs
    EventHandlers/                 handlers of domain or other modules' integration events for this feature
    Shared/                        DTOs, mapping, and policies used by several use cases of this feature; past six files: named groups
<Module>.Infrastructure/
  Persistence/                     <Module>DbContext.cs, design-time factory, converters, interceptors, transaction helpers
  Persistence/Configurations/      entity configurations, persistence-only rows and value generators; past six files: <Aggregate>/ subfolders
  Persistence/Repositories/        repositories, stores, readers and writers; past six files: <Aggregate>/ subfolders
  Persistence/Seeding/             seeders and their data files
  Persistence/Migrations/          generated by EF; never moved or edited by hand
  Integrations/<System>/           external clients such as 1C, Telegram, storage; past six files: named parts (Pages/, Cabinets/)
  Adapters/<Provider>/             adapters from another module's Contracts to this module's own ports
  Contracts/<Feature>/             implementations of the module's own Contracts interfaces
  DependencyInjection/             registration of the layer
<Module>.Api/
  Endpoints/<Feature>/             <Feature>Endpoints.cs: the route group (prefix, policy, tags); one MapGroup per audience
  Endpoints/<Feature>/<UseCase>/   <UseCase>Endpoint.cs and the request/response types only this use case uses
  Endpoints/<Feature>/Shared/      request/response types and mappers several use cases of the feature use (or a named group: Detail/)
  Endpoints/Shared/                types several features of the module use
  Access/                          policy names and actor claims
  Middleware/                      module middleware, when the module has one
  DependencyInjection/             Add<Module>Module(), Map<Module>Endpoints()
<Module>.Contracts/
  <Feature>/                       interfaces, DTOs, integration events, constants other modules use
```

- **Domain.** One folder per aggregate holds its root, child entities, value objects, enums, errors, and events. When an aggregate folder grows past six files, its root and entities stay on top and the rest moves into `ValueObjects/`, `Enums/`, `Errors/`, or a sub-concept folder (`Lines/`, `Photos/`, `Rules/`); two aggregates never share one folder. A partial class may keep its parts next to the concept they cover (`Products/Sewing/Product.SewingComposition.cs`); the parts keep the class namespace. A value object used by several aggregates gets a folder named after the concept (`Money/`, `Slugs/`). `ValueObjects/`, `Enums/` and `Errors/` live only inside an aggregate folder, never at the project root (`DomainFolderTests`).
- **Application, one use case = one folder.** Every use case is one folder under `Commands/` (changes state) or `Queries/` (reads only), named after the action (`PlaceOrder`, `GetOrderDetails`). The folder holds, flat and together, everything of that use case: the request (`<UseCase>Command` or `<UseCase>Query`), its handler (`<UseCase>Handler`), its validator (`<UseCase>Validator`), and its result (`<UseCase>Response` for a command, `<Name>Dto` for a query). One request per folder: a second query or command is a second folder. A use case stays flat while it fits six files; past that its request, handler and validator stay on top and the rest goes into named subfolders of at least two files (`Specs/`, `Rows/`, `Results/`, or a sub-concept such as `Plan/`, `Drafts/`). A type that only one use case uses lives in that use case, not in `Shared/`; a type that two use cases share goes to the feature's `Shared/`, which past six files splits into named groups (`Public/`, `Admin/`, `Booking/`, `Responses/`). `Abstractions/` past six files splits by area (`Pricing/`, `Sewing/`, `KeepinCrm/`). Ports that Application needs from the outside world (repositories, unit of work, clock, read `DbContext` interfaces, external services) live in `Abstractions/` and are implemented in Infrastructure. A command handler never returns a read model bigger than the new identifier or status; a query handler never changes state. Admin, public, and mobile variants of the same feature live in the same feature folder as separate use cases (`GetRedirects`, `GetPublicRedirects`), not in separate `Public…` feature folders. A use case's request and response types live in its folder; the name `Contracts` is reserved for the module's Contracts project. `tests/ArchitectureTests/Layers/ApplicationLayoutTests.cs` checks it: only `Abstractions/`, `Features/` and `DependencyInjection/` at the project root (plus Identity `Security/`), only `Commands/`, `Queries/`, `EventHandlers/`, `Shared/` in a feature, subfolders in a use case only past six files, and every handler named `<UseCase>Handler` in its own folder.
- **Infrastructure.** `Persistence/` holds the `DbContext` and what belongs to it on top, then `Configurations/` (EF mappings), `Repositories/` (code that reads and writes), `Seeding/` and `Migrations/`. Inside `Configurations/` and `Repositories/` files stay flat up to six; past that they go into subfolders named after the aggregate or a business group (`Quotes/Items/`, `Pricing/Ppe/`), never one folder per file. Moving a configuration changes no table: check with `dotnet ef migrations has-pending-model-changes`, and never touch migration history. Integrations are grouped by external system.
- **Api (Minimal API).** Endpoints are grouped by the same features as Application, never in one flat `Endpoints/` folder. `Endpoints/<Feature>/<Feature>Endpoints.cs` maps the feature's groups (admin, public, mobile) with their route prefix, authorization policy, and tags. One use case = one folder: `Endpoints/<Feature>/<UseCase>/<UseCase>Endpoint.cs` with the HTTP request and response types only it uses; a type that several use cases share sits in the feature's `Shared/` (or a named group such as `Detail/`), and one several features share in `Endpoints/Shared/`. The project root holds only `Access/`, `DependencyInjection/`, `Endpoints/` and an optional `Middleware/`; `tests/ArchitectureTests/Layers/Api/ApiLayoutTests.cs` checks both. The endpoint maps the `Request` to the Application command or query; the HTTP request is never bound straight to a command or query, so the API contract and the use case can change separately. Every endpoint names itself with `WithName` (camelCase operation id) and `WithSummary`, declares `Produces<T>`/`ProducesProblem`, and the build writes the OpenAPI document from these ([ADR-0015](../architecture/decisions/0015-openapi-generated-from-code.md)).

### Folder size

The folder axiom applies to every backend folder in `src/` and `tests/`: modules, BuildingBlocks, hosts, jobs and all test projects.

- A folder holds at most six `.cs` files. When it would hold more, split it by meaning into named subfolders of at least two files each: a sub-concept (`Quotes/Items/`, `Sewing/Composition/`), an audience (`Public/`, `Admin/`), or the per-aggregate type folders above. Never one folder per file, and no new one-file folders.
- No empty folders, and no wrapper folders (no files and a single subfolder). Not wrappers: the project container (`Catalog.Api/Catalog.Api`) and the layout levels these rules require (`Features/<Feature>/`, `Commands/`, `Queries/`, `EventHandlers/`, `Endpoints/`, `Contracts/`, `Adapters/`, `Integrations/`, `Seeding/`).
- Only generated code is exempt: EF `Migrations/`, build output.
- `tests/ArchitectureTests/Folders/FolderSizeTests.cs` fails on a folder with more than six files, an empty folder or a wrapper. Every audit checks the axiom.

## Layer responsibilities and the handler

| Where | Does | Example |
| --- | --- | --- |
| Handler (Application) | the order of steps | load, call the domain, save |
| Aggregate (Domain) | the rules | no zero quantity, minimum order sum 500, a shipped order cannot be cancelled |
| Infrastructure | how exactly data is stored and fetched | EF Core, the 1C HTTP client |
| Api | HTTP | route, request model, status codes |

A command handler follows five steps:

1. Load the data it needs (aggregates through the module's ports, read models through `Contracts` of other modules).
2. Check what needs outside data: the referenced product exists, a slug is free, a configured root category is excluded. Return `NotFound` / `Invalid` / `Conflict` here.
3. Call the aggregate's method; the business rules are checked there and raise a domain error. The handler does not repeat or replace them (no `if (order.Status == Shipped) return Conflict` next to `order.Cancel()`); the pipeline maps a domain error to the response.
4. Save everything with one `SaveChanges`, that is one transaction. A batch command that processes items independently (an import, a migration of old files) may save once per item and says so in its summary.
5. Return a simple result: the new id, a status, or a DTO from the use-case folder, never a domain entity or value object.

- **Rich domain.** Entities have private setters and change state only through methods that check their invariants; a rule that involves only one aggregate's own data lives in that aggregate, not in the handler. A rule that needs several aggregates of the same module goes to a domain service in `Domain/<Aggregate>/`, called by the handler.
- **Queries** read through projections straight to DTOs (`Select`), never load aggregates to map them, and never call `SaveChanges`.
- **Api** endpoints map the HTTP request to one Mediator command or query and the result to HTTP through the one error mapper; they hold no rule, no query, no `try`/`catch`, and no domain type. One endpoint never sends two messages: if the second fails, the first is already saved. Steps that belong together are one command that saves once; work that may happen later goes through the outbox.
- The architecture tests check that Domain entities have no public setters, that roots have no public constructor, that every business module marks its roots, that a persistence port exposes a writable `DbSet` only for roots and that a root's `Id` is its own id type, never a bare number, text or GUID (`AggregateRootTests`), and that Api code uses no Domain type (`ApiDomainTypesTests`). Domain enums are the one exception: they are plain value lists the OpenAPI contract shows by name, so a request may carry `LedgerScope` or `ProductType`. Constants and checks the Api needs come from Application (`SiteLanguages`, `SiteGalleryKeys`, Identity's `AccessCheck` and `AccessRoles`).

## Test structure

Tests mirror the code they check, so a test is found the same way as its code.

```text
tests/UnitTests/<Module>/Domain/<Aggregate>/                <Aggregate>Tests.cs
tests/UnitTests/<Module>/Application/<Feature>/             <UseCase>HandlerTests.cs, <UseCase>ValidatorTests.cs
tests/<Kind>/<Module>/<Feature>/                            past six files a module's tests split by feature (Content/Articles, Crm/Quotes/Items)
tests/IntegrationTests/<Module>/Api/<Feature>/              HTTP tests of the feature's endpoints
tests/IntegrationTests/<Module>/Persistence/<Aggregate>/    database tests of that aggregate
tests/IntegrationTests/<Module>/Integrations/<System>/      external system adapters
tests/IntegrationTests/<Module>/Contracts/<Feature>/        the module's Contracts implementations
tests/IntegrationTests/Platform/                            host, pipeline, the Host.Seed job dispatcher
tests/<Kind>/Jobs/<Job>/                                    the src/Jobs projects (CatalogImport, SewingPricing)
tests/ArchitectureTests/<Rule>/                             one folder per rule group: Layers, Modules, Folders
tests/<Kind>/TestSupport/                                   factories, fakes, builders shared by that test project
```

- A test file sits in exactly one module (or `Jobs`, `Platform`, `TestSupport`) folder and one layer folder; a namespace follows its path. `tests/ArchitectureTests/Folders/TestLayoutTests.cs` checks the module folder and the namespace. No loose files at a test project root and no folders such as `Misc/`, `Helpers/`, `Common/`, or `Temp/`.
- CI runs only the affected tests on a pull request. A change in `src/<Module>/` or `tests/*/<Module>/` runs the unit and integration tests of that module and of every module whose projects reference it (read from the `.csproj` references, not a hand-kept list). A change in `src/Jobs/` or `tests/*/Jobs/` runs the job tests and the Catalog and Reference tests (their database fixture seeds through the jobs); a change that selects Catalog or Reference also runs the job tests. Shared building blocks, hosts, build files (`Directory.*.props`, the solution), test support, and CI files run everything; documentation runs no module tests. Architecture tests and `Platform` integration tests always run, and a push to the main branch runs everything as the safety net before deploy. The selection script and its own tests live in `tools/ci/`, and the selection relies on the `tests/<Project>/<Module>/` folder and namespace rule above.
- Every module has at least: unit tests of its Domain aggregates, unit tests of its command and query handlers and validators, integration tests of its endpoints and persistence, and its place in the architecture tests.

## Architecture tests

The rules above are only real when a test fails on a violation. The architecture test project checks, for every business module:

- project references: Domain only `BuildingBlocks.Domain`; Application, Infrastructure, and Api reference another module only through its `Contracts`; `Contracts` references no module project;
- code dependencies (namespaces), the same rules, so a transitive reference cannot bypass them;
- Api endpoints do not use Infrastructure types;
- `Layers/Api/EndpointSingleMessageTests`: an endpoint sends at most one command or query (a send in a loop counts as several), and in an Api project only endpoints and middleware send;
- AI adapters: an optional `<Module>.Mcp` references only its own `Application` and `Contracts`, other `Contracts` and `BuildingBlocks.Api`, and only its own `Api` references it; only `*.Mcp` and `BuildingBlocks.Api` reference the MCP SDK; model packages appear only in Infrastructure and `BuildingBlocks.Integrations.*` projects ([AI adapters](#ai-adapters-inbound-and-outbound));
- folders: no type folders (`Entities`, `Enums`, `Errors`, `ValueObjects`, `Configurations`, `Interfaces`, `DTOs`, `Models`, `Common`, `Helpers`, `Utils`), command and query handlers sit under `Features.<Feature>.Commands.<UseCase>` / `.Queries.<UseCase>` with no deeper folder, each use-case namespace holds one request and one handler, ports sit in `Abstractions`;
- hosts contain no class that implements a module port;
- each module's EF model maps only its own entities, with no navigation or foreign key to another module's entity or schema;
- test sources sit in a responsibility folder and their namespace follows the path.

A new module, layer, or rule is added to these tests in the same change, test first: the new architecture test must fail on the old code (Red) before the code is moved (Green), as the project's testing rules require for any behavior.

## Hosts and jobs

A host is the composition root, nothing more.

```text
Host.Api/
  Program.cs                       pipeline and startup
  appsettings*.json, Dockerfile
  DependencyInjection/             one file per technical concern: modules list, security, web, observability, options
```

- The host calls `Add<Module>Module()` for each module and configures cross-cutting concerns (authentication, CORS, logging, health checks, OpenAPI). It does not contain readers, adapters, notifiers, or any class that knows two modules' data; such a class belongs to a module's Infrastructure behind a `Contracts` interface.
- Access policies are declared once in the host from the names in `Identity.Contracts` (or the project's access module).
- A job or seed host (`Host.Jobs`, `Host.Seed`) only parses the command line, picks the job, and runs it. The job's logic is a use case of the module that owns the data (a command in its Application, run through Mediator or a published job interface in its `Contracts`), or a separate job project for a large one-off import. In Host.Seed a step sends the module command through `JobCommands.SendAsync` (a failed result fails the step with the module's reason); `JobDependencyTests.Seed_host_jobs_are_thin_runners` checks that no job uses a module Infrastructure, a DbContext or resolves any service but `ISender` and `ILoggerFactory`.
- A job project has its own folders by step (`Source/`, `Planning/`, `Execution/`), references the owning module's `Contracts` (or, for a data import that owns no tables, that module's Infrastructure as a documented exception), and never maps another module's tables in its own `DbContext`.

## Database schema per module

- Each module owns its tables in its own PostgreSQL schema, named after the module in lower case (`content`, `crm`). Its `DbContext` calls `modelBuilder.HasDefaultSchema("<module>")`.
- Keep the module's migration history in its schema: `UseNpgsql(connection, x => x.MigrationsHistoryTable("__EFMigrationsHistory", "<module>"))`, in both runtime registration and the design-time factory.
- One module's `DbContext` maps only its own tables. Do not add foreign keys, joins, or EF navigation to another module's tables; store the other module's identifier as a value and read its data through that module's `Contracts`.
- **No entity of another module inside an entity.** An entity never holds a navigation property, a collection, or a field typed with another module's entity (for example, `OrderLine.Product` from the Catalog domain). It keeps the other module's id as a plain value (`ProductId`, no foreign key) and a snapshot of what the owning aggregate needs at that moment (`ProductName`, `UnitPrice`), so an order still reads correctly after the product changes or disappears.
- The first migration of a new module creates its schema; check it against an empty database as the [database rules](database-rules.md) require.

## Extensibility without over-engineering

Add new behavior by adding a class, not by editing a growing chain of conditions, but only when the need is real.

| What is added | Tool | Example |
| --- | --- | --- |
| Another variant of the same action | Strategy: one port in `Application/Abstractions/`, one implementation per variant in Infrastructure, chosen through keyed DI or a registry, never a growing `switch` | Delivery providers, payment methods |
| The same behavior around every use case | A Mediator pipeline behavior in `BuildingBlocks.Application/Behaviors/` | Logging, validation, performance, transactions |
| Another reaction to something that happened | A new domain or integration event handler; across modules or to an outside system through the outbox | «Order placed» → notification, export to the accounting system |
| Switching a capability on or off without a deploy | A feature flag, only by a recorded product decision, with an owner and a removal date | Gradual rollout of a new checkout |

- **Rule of three.** Introduce the abstraction at the third variant, reaction, or copy, not before. Two cases stay a plain `if` or a short `switch`; mapping an enum to a name or a status is not a growing chain and stays a `switch` expression.
- No speculative interfaces, factories, base classes, generic repositories, or plug-in points "for the future". An interface exists only for a port (an outside dependency that Application must not know) or for a variant that already has at least two implementations.
- A pipeline behavior holds only cross-cutting plumbing; business rules stay in Domain and handlers.
- An audit reports both directions: a `switch` or `if` chain on a type or code that has reached three branches in more than one place, and an abstraction with a single implementation and no port role.

## Domain model (DDD)

Modules are bounded contexts; a module with business rules models them with aggregates. A plain reference module (lists, settings) may stay simple, but whatever it has follows the rules below. The architect checklist for these rules is `DDD-01…DDD-19`.

- **Context map.** The C4 component diagram is the context map, and the [system map](../architecture/overview/system-map.md) names every module and host; `tools/docs/check_module_maps.py` fails CI when a module, host, endpoint folder or feature card is missing from the maps. The diagram shows every module and outside system, and on every arrow how they talk (`X.Contracts` call, outbox message or event, anti-corruption layer for an outside system). Two modules never reference each other's `Contracts` both ways; one direction becomes an outbox message, or the shared part moves to its owner, with an ADR. An outside system's DTOs stay in `Infrastructure` (its integration folder); Domain and Application see only the module's own types.
- **How to check yourself.** Ask about the object: «does it have a rule that can be broken?» (for example «a shipped order cannot be cancelled», «stock cannot go below zero»). **Yes**: make it a full aggregate: methods that check the rule and return a result, children through the root, reactions through events or the outbox, unit tests of the invariants. **No** (a reference list, a setting, a log record): keep a simple class; the root marker (`IAggregateRoot` / base `AggregateRoot`) may stay for uniformity, and the factory and private setters stay, but add nothing on top: no events, domain services, extra value objects, or methods only for the sake of DDD.
- **Aggregates and roots.** An aggregate is a root and the child entities and value objects that change with it. Only the root carries `IAggregateRoot`; a child (a line, a translation, a cover, a change log row) does not. The [module map](../architecture/overview/modules.md) lists each module's aggregates. State changes only through the root's methods, which check the rule and return a result; children are reached and changed through the root (private list exposed as `IReadOnlyList`); no public setters.
- **Four aggregate rules.**
  1. *Small.* A root holds only what its invariants need. A collection that grows without limit (every order of a customer, a change history, stock movements) is not part of it; it is its own record or aggregate, or at least never loaded by ordinary commands.
  2. *Other aggregates by id only.* A domain class keeps `CustomerId`, never a `Customer` navigation; across modules the id is a value without a foreign key.
  3. *One transaction, one aggregate.* A command changes one root. Never two modules in one transaction: the other module reacts to an outbox message. Two roots of the same module in one command need a reason written in the feature's SDD (for example an atomic transfer between two stock lines); otherwise they are one aggregate or the second change is a reaction.
  4. *Repository for the root only.* A repository (or a `DbSet` written by handlers) exists for roots; children are saved through their root. A generic repository is constrained to `IAggregateRoot`, which works only while the marker is on roots alone. Queries may read any table without tracking.
- **Value objects.** A concept with rules or several fields (money, quantity, slug, phone, period) is a value object, not a bare `decimal` or `string`. It has no id, never changes after creation, and compares by value: write it as a `sealed record` or `readonly record struct` (C# gives value equality, `==` and `GetHashCode`), created through `Create(...)` that validates and returns a result. Map it with `ComplexProperty`/`OwnsOne` or a value converter.
- **Strongly typed ids.** Every aggregate root has its own id type (`OrderId`, `CustomerId`), and every reference to that aggregate uses it, so the compiler rejects a `CustomerId` where an `OrderId` is expected. Write it as a `readonly record struct` with a `Value`, mapped by an EF Core value converter or convention; a child entity whose id never leaves the aggregate may keep a plain id. An id that another module's domain stores lives in the shared kernel (`BuildingBlocks.Domain`), because a `Domain` project may reference nothing else; an id used only inside its module stays beside its root. A repository picks one technique for ids and value objects (hand-written `record struct` or a source generator such as Vogen) and records it below.
- **Factories.** Constructors are `private` (the parameterless one is for EF Core). An aggregate or value object is created by a static factory method on the type (`Order.Create(...)`, `Supplier.CreateFromKeepinCrm(...)`) that checks the input and returns `Result<T>` (a record with nothing to check, such as a journal row, returns the object itself); several ways of creating get several named methods. A child is created by its root (`internal` constructor) or by its own `Create` when a handler builds it for the root. A separate factory class or domain service exists only when creation needs several aggregates or outside data. This is not the speculative factory forbidden under extensibility.
- **CQRS level.** Level 1 (CQRS-lite) is the default: commands change state through the aggregate with one `SaveChanges`, queries never write and read straight into DTOs (`AsNoTracking`, `Select`). Level 2, a separate read table or projection, only for a concrete slow screen when indexes no longer help, with the measurement and the refresh method in an ADR; the read model class lives in Infrastructure, not in Domain. Level 3, a separate read database or search engine, only when reads are very heavy or a special search is needed, and only with the owner's recorded consent to eventual consistency. A plain CRUD module (reference list, settings) gets no CQRS beyond the standard use-case folders: no read models or extra layers.
- **Reactions between aggregates and modules.** BreviERP raises domain events ([ADR-0016](../architecture/decisions/0016-domain-events-to-activity-log.md)): records in the past tense in the module's Domain, raised by the root with `Raise`, turned into outbox messages in the same transaction by `DomainEventOutboxInterceptor`; today they feed «Журнал дій». A reaction of another module is an outbox message handled idempotently (for example `RecordFabricHistoryOutboxHandler`); never an in-memory dispatch after the commit.

- **BreviERP aggregates.** The [module map](../architecture/overview/modules.md) lists every module's roots and children. A module's `DbContext` interface (or store) exposes a writable `DbSet` only for roots; a child is exposed, when a query needs it, as a read-only `IQueryable` (`AsNoTracking`), so a handler cannot add or remove it on its own. Children moved behind their root: production order files (`ProductionOrder.AddFile` / `RemoveFile`, which check the item belongs to the order), purchase payment links (`PurchaseMessage.LinkPayment` / `UnlinkPayment`, which refuse a second active link), bank statement lines (`BankStatement.Create` makes them, `EditLine` checks the statement is still a preview), and the read-only order history, quote history and lead calls. A change history (production order, quote, manager task) is never loaded with its root: the root keeps only the lines the current command adds (`NewChanges` / `NewEvents`, saved by the same `SaveChanges`), and screens read the saved history by a query on the module's `IQueryable` (`OrderChanges`, `QuoteEvents`, `ManagerTaskEvents`); `AggregateRootTests` forbids an `Include` of a `New*` navigation. Kept as their own records, decided with the self-check: the many-to-many `SiteCategoryProduct`, payroll payments, adjustments and months, the Telegram delivery state, the purchase register's files, source rows and revisions, and the append-only journals (time changes, review changes, document history, recognition attempts, movement revisions, sent reminders, `AuditEntry`, `ActivityEntry`); they carry the marker because handlers write them through their own `DbSet`. `FabricMovement` is created only by its `FabricStock` (the stock keeps the balance) and is then its own record, never loaded as a collection, because a stock line's movements grow without limit.
- **BreviERP choice for ids and value objects.** New id and value-object types are hand-written `readonly record struct` / `sealed record` types; the existing Vogen types (Reference, Accounting) move to the same form when their aggregate is next changed. An id is `public readonly record struct <Root>Id(<type> Value);` beside its root, or in the aggregate's `Identifiers/` folder when the folder would pass six files. A module's `DbContext` maps all its ids at once with `configurationBuilder.AddTypedIds(<domain assembly>)` (`BuildingBlocks.Infrastructure/Database/TypedIdConventions.cs`), so a key, a reference inside the module and a nullable reference need no converter of their own; an id that is sorted in memory (a ledger order, a tree) also implements `IComparable<T>`; a whole-number id that keys its own table is generated by the database as a bare `int`/`long` key is (say `ValueGeneratedNever()` when the code sets it), and seed rows (`HasData`) write the id type. An id that another module stores is a kernel type in `BuildingBlocks.Domain/Identifiers/<Group>/` (`People/UserId`, `People/CustomerId`, `ReferenceData/FabricId`, `SupplierId`, `GarmentAccessoryId`, `GarmentPartOperationId`, `ProductSectionId`, `Products/ProductId`, `ArticleId`, `MediaFileId`, `Orders/QuoteId`, `QuoteItemId`, `QuoteOptionId`, `ProductionOrderId`, `ProductionItemId`), mapped by the same `AddTypedIds`; `Contracts`, commands and DTOs keep the plain number, Application wraps it (`new UserId(command.UserId)`, `UserId.FromNullable(...)`), and a module never wraps another module's id in a type of its own ([ADR-0020](../architecture/decisions/0020-shared-kernel-ids-across-modules.md)). `ModuleDataIsolationTests.Each_module_model_matches_its_latest_migration_snapshot` fails when a mapping change would change the schema.

## Errors

Business outcomes travel as results; exceptions are only for the unexpected.

- **One error type.** The shared kernel defines `Error(Code, Message, Type)` with `ErrorType` = `Validation`, `NotFound`, `Conflict`, `Forbidden` (and `Unexpected`). Each module's Domain keeps its errors in static `<Aggregate>Errors` classes with stable codes such as `Orders.AlreadyShipped`. Domain and Application never mention HTTP: no status codes, `IResult`/`IActionResult`, `HttpContext`, or `BadHttpRequestException`.
- **Results, not exceptions, for business rules.** Every business rule in Domain, from "name is required" and "too long" to "only a draft can be published", reports a typed error through a result (`order.Cancel()` returns `Result`, a factory returns `Result<Order>`); the handler returns that error. Throw only for programming errors (`ArgumentNullException` guards, an impossible state) and real failures (database down, missing configuration). Do not throw a business exception and catch it in a controller or pipeline behavior to turn it into a status code.
- **One mapper.** Exactly one place in the shared Api layer maps `ErrorType` to HTTP: `Validation` 400, `NotFound` 404, `Conflict` 409, `Forbidden` 403, anything else 500. Endpoints call it; they never pick status codes from a result themselves and never wrap handlers in `try`/`catch`. The error body is `ProblemDetails` (`ApiProblems` in `BuildingBlocks.Api/Errors`): 400 has the validation errors under `errors` by field; 409, 422 and 503 have the reasons in `detail` and as the `errors` list; an `Unavailable` result is 503 and an endpoint whose `Error` means an outside refusal uses `ToHttpResultWithRefusal` (422). An endpoint that refuses a request before its handler (a missing file, a bad query value) answers `ApiProblems.BadRequest` with a Ukrainian `detail`. Every body has a machine-readable `code` (`ProblemCodes`) and `traceId`; a middleware that refuses a request answers through `ApiProblems` too, never plain text.
- **One global exception handler.** The host registers `AddApiProblemDetails()`, `AddExceptionHandler<GlobalExceptionHandler>()`, and `UseExceptionHandler()`. The handler logs the exception and answers 500 as `ProblemDetails` with the `traceId`; the client never gets the exception text or a stack trace (the developer page is for local development only). A job host logs a failed run and exits non-zero.
- **Language.** Messages a user can see (validation and business errors) are written in the users' language; codes and logs stay in English.

## Validation

- Server validation is mandatory. Frontend validation is only for user experience and is never a reason to skip a server check.
- Every command and every query that accepts client input has a FluentValidation validator (`<UseCase>Validator`) in the use-case folder. `ValidationBehavior` runs it before the handler and turns failures into a `Validation` error with the field name.
- Validators check the shape of the input: required fields, lengths, ranges, formats, and paging limits. Business invariants and state checks stay in Domain or the handler; do not query the database from a validator unless the project documents an exception.
- Validation messages are in the users' language: set FluentValidation's `LanguageManager` culture for the built-in messages, and write custom `WithMessage` texts in that language.
- Do not repeat validator rules in endpoints or request models.

## BreviERP specifics

- Business modules: `Accounting`, `Ai`, `Catalog`, `Content`, `Crm`, `Deals`, `Identity`, `Media`, `Production`, `Purchasing`, `Reference`, `Reminders`, `Warehouse`. Projects live in `src/Modules/<Module>/<Module>.<Layer>/<Module>.<Layer>/`, including `<Module>.Contracts`.
- Hosts are `src/Bootstrapper/Host.Api` (HTTP) and `src/Bootstrapper/Host.Seed` (migrations, seed, Cloud Run jobs). Register a new module in both when it has jobs or seed data.
- Operational jobs are in `src/Jobs` ([jobs overview](../../../src/Jobs/README.md)). `CatalogImport` and `SewingPricing` are data imports that may reference `Catalog.Infrastructure` and `Reference.Infrastructure` (the documented exception above).
- Architecture tests list the modules in `tests/ArchitectureTests/`; add a new module there.
- Container checks: `Host.Api` and `Host.Seed` turn on `ValidateScopes` and `ValidateOnBuild` in every environment; `tests/IntegrationTests/Platform/DependencyInjection/ServiceProviderValidationTests.cs` builds both containers in Production mode without a database. Each module registers its validators in `Add<Module>Module()` through `AddModuleValidators` (`BuildingBlocks.Application`), which skips child validators that a parent builds with `new`.
- Validation: `AddModuleValidators` switches FluentValidation to `UkrainianValidationLanguage` (`BuildingBlocks.Application/Validation`): the built-in messages are Ukrainian whatever the request culture and never name the field, because the admin shows each message under its own field. `tests/IntegrationTests/Platform/Validation/ValidationCoverageTests.cs` fails when a command or query with input has no validator or when a validator message is not Ukrainian or contains `{PropertyName}`. A request whose response is not `Result` (for example `PagedResult`) gets its validation failures from `GlobalExceptionHandler` as a 400 `ProblemDetails` with `errors` by field.
- Data isolation: `tests/IntegrationTests/Platform/Data/ModuleDataIsolationTests.cs` builds the EF model of every module `DbContext` in the API container (no database) and fails on an entity, navigation, or foreign key of another module or schema. Audit 2026-11-14: all 12 models are clean and no migration creates a cross-schema foreign key; the only cross-schema SQL is the one-time data takeover in the first Media and Warehouse migrations. Cross-module ids keep snapshots (Crm quote items, Production items and orders, Warehouse stock and movements, Content page texts).
- Errors: `GlobalExceptionHandler` (`BuildingBlocks.Api/Errors`) is the one place that turns an exception into an answer: `ValidationException` 400, `BadHttpRequestException` its status, anything else 500 «Сталася помилка на сервері.», always with `code` and `traceId` and never with the exception text; `tests/HostApiTests/Errors/GlobalExceptionHandlerTests.cs` guards it. `ExceptionBehavior` keeps only a unique-key violation → 409. `Error(Code, Message, ErrorType)` lives in `BuildingBlocks.Domain/Errors`; `ErrorResults.ToResult()` (`BuildingBlocks.Application/Errors`) is the one place that turns it into an `Ardalis.Result` (`Validation` → Invalid with the code as the key, `NotFound`, `Conflict`, `Forbidden`, `Unexpected` → Error). Business rules never throw: Domain factories return `DomainResult<T>`, changing methods return `DomainResult`, all checks run before the first change, and handlers answer with `error.ToResult()`; a `throw` stays only for a programmer error (default id, an argument the server itself built) and becomes 500. Imports and seeders check a row first and skip or report it. There is no `DomainException`. Parsers of uploaded files and sheets (bank statement, leads tab, old «Фінанси» export) return the error too. An exception stays only at a port that talks to the outside (Google Sheets, Telegram, OpenAI, file storage, a file reader that cannot open the file) and for a lost race found by `SaveChanges` (`DbUpdateConcurrencyException`, `ReferencePricingConflictException`); the handler catches that one type and answers with its Ukrainian message, and a cleanup `catch` always rethrows. `tests/UnitTests/Platform/Errors/ErrorTests.cs` fails when a module `*Errors` factory returns a non-Ukrainian message or a code without the module prefix.
- `Crm` is the reference implementation of a module schema: `HasDefaultSchema("crm")` and `MigrationsHistoryTable("__EFMigrationsHistory", "crm")`.

## Known deviations

Existing code that does not follow these rules yet. Do not copy it into new code. The [architecture audit of 2026-11-14](../architecture/README.md#structure-migration) moves it to the rules in stages; remove a row when its stage is merged.

| Where | Deviation | Plan |
| --- | --- | --- |
| Api projects on MVC controllers | Fixed 2026-11-14: every module is Minimal API, `Api/Endpoints/<Feature>/` with `<Feature>Endpoints.cs` and one `<UseCase>/` folder per operation; the host maps `MapModuleEndpoints()` and has no MVC. `tests/ArchitectureTests/Layers/Api/ApiLayoutTests.cs` forbids controllers; `tests/HostApiTests/EndpointInventoryTests.cs` compares method, route, name, access rule, «Права доступу» action, size limits and rate limit of every endpoint with `Endpoints.snapshot.txt`. Parity notes: multipart binds `IFormFile?` and `[FromForm]` fields with `.DisableAntiforgery()`; roles as `new AuthorizeAttribute { Roles }`; `[ResponseCache]` as `WithPublicResponseCache`; global MVC filters became middleware | Done |
| Handlers against the five steps (final audit 2026-11-14) | Fixed 2026-11-17: `ReminderButtonHandler` saves once (the press and the cards that lose their buttons), then calls Telegram. Long handlers checked: `GetFinanceReport` (read model), `RepriceQuote`, `ImportGarmentPartOperations`, `ImportOldSitePhotos` (orchestration over ports; their rules already sit in Domain); `UploadFinanceAttachment` checks the operation is active and the size before reading the whole stream (the limit is `FinanceAttachment.MaxBytes`), kept in the handler because the file is streamed. Fixed in stage 10: one save in `CreateProductionOrder`/`CopyProductionOrder` (a missing Telegram delivery row reads as «Не надіслано»), one transaction in `ImportOldSiteCategories`, the bank-line counterparty rule moved from `BookBankStatement` into `BankStatementLine`; `LinkPurchasePayment` already saved once inside its write scope. Fixed 2026-11-17: `PreviewPpePrices` answers with its own `PpePricePreview` | Done |
| `tests/*` | Every test is in its module folder (stage 9), but inside a module tests are grouped by feature (`Catalog/Pricing/Ppe/`, `Crm/`), not yet by layer (`Domain/`, `Application/`, `Api/`, `Persistence/`); `tests/ArchitectureTests/` is flat, not one folder per rule group | Move a test file into its layer folder when it changes; no bulk move |
| Every module | Fixed 2026-11-17: every root has its own id type and `AggregateRootTests.Roots_have_a_typed_id` keeps it so. Fixed 2026-11-18: every reference to another module's aggregate is a kernel id: users and customers (`UserId`, `CustomerId`), fabrics, suppliers, accessories, operations and sections (reference-data ids), products, articles and photos (`ProductId`, `ArticleId`, `MediaFileId`), quotes and production orders with their items (`QuoteId`, `QuoteItemId`, `QuoteOptionId`, `ProductionOrderId`, `ProductionItemId`) ([ADR-0020](../architecture/decisions/0020-shared-kernel-ids-across-modules.md)) | Done; a new cross-module reference uses a kernel id from the start |
| Module graph | Fixed 2026-11-18: the five mutual pairs (Crm ↔ Production, Production ↔ Warehouse, Catalog ↔ Reference, Catalog ↔ Media, Crm ↔ Media) and the cycle ActivityLog → Identity → Media → ActivityLog that the new test found now point one way; the upstream module declares a port in its own `Contracts` and the downstream module implements it ([ADR-0019](../architecture/decisions/0019-module-graph-without-cycles.md)). `ContractsDependencyTests.Modules_do_not_depend_on_each_other_in_a_cycle` keeps it so | — |
| Client public id across modules | A client of Counterparties is referred to by its public id as a bare `Guid` (`CustomerPublicId`) in Crm (`Quote`, `QuoteSnapshot`, `ManagerTask`, `ManagerTaskDraft`, `ManagerTaskKeepinCard`, `EmbroiderySavedCalculation`) and Deals (`Deal`), not by a kernel id type; the internal `CustomerId` already is one. Found again by the TSK-002 audit (2026-12-09); not changed there because it is a repo-wide pattern and the column stays `uuid` either way | Add `CustomerPublicId` as a kernel id in `BuildingBlocks.Domain/Identifiers/People/` and switch all users in one change (mapping only, no migration; `ModuleDataIsolationTests` proves the schema is unchanged) |
| Counterparties error codes | Clients and suppliers moved from Crm and Reference to Counterparties ([CP-001](../specs/counterparties/001-counterparties-module/README.md) R-02) but keep their codes `crm.customer_*`, `crm.contact*`, `crm.channel_*`, `crm.merge_*`, `crm.external_identity_conflict` and `Reference.Supplier.*`, because the admin and saved answers already handle them. `tests/UnitTests/Platform/Errors/ErrorTests.cs` checks the Counterparties assembly with an explicit allow-list of these two prefixes (`KeptLegacyPrefixes`) | Rename to `Counterparties.*` in a later change, then drop the allow-list. Not done in CP-001 release 2 (2026-12-16), which only removed the aliases and old tables; brevi-web `master` matches none of these codes, so the rename needs no admin change |
