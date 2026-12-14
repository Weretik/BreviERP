# AI navigation: BreviERP

This is a short entry point for working in this backend repository. Its code and documentation define the actual rules, architecture, tools, and commands. Read only the sources needed for the specific task. This file applies throughout the repository unless a nested `AGENTS.md` provides more specific instructions.

## Product

BreviERP is the backend for Brevi, which sells in-house sewn products (Sewing: priced from fabrics, accessories, and sewing operations) and resold personal protective equipment (PPE: priced from versioned supplier offers). Terms are in the [glossary](docs/product/glossary.md).

## Project context

- [Architecture](docs/sdd/architecture/README.md) — modules, layers, and dependency boundaries.
- [Architecture decisions (ADR)](docs/sdd/architecture/decisions/README.md) and [C4 diagrams](docs/sdd/architecture/c4/README.md) — why the system is built this way and how its parts connect. A new lasting decision (module, external system, way to run work or deploy) gets an ADR and a C4 update in the same change; the full architecture audit reports missing ones.
- [Quality targets](docs/sdd/architecture/overview/quality-targets.md) — speed, availability, freshness, RPO/RTO and cost in numbers. Every architecture review, audit, and feature design starts here: missing targets or current values are the first finding, and no speed or reliability verdict is given without them.
- [Module rules](docs/sdd/standards/module-rules.md) — every module is `Api`, `Application`, `Contracts`, `Domain`, `Infrastructure`, plus an optional `<Module>.Mcp` for MCP tools (inbound: an AI client calls us), while a model client (outbound: we call a model) lives in `Infrastructure` behind an `Application` port ([ADR-0024](docs/sdd/architecture/decisions/0024-ai-adapters-mcp-project-and-model-clients.md)); another module is used only through its `Contracts` ([ADR-0006](docs/sdd/architecture/decisions/0006-module-contracts.md)), and the module graph has no cycle: when an upstream module needs a downstream one, it declares a port in its own `Contracts` that the downstream module implements ([ADR-0019](docs/sdd/architecture/decisions/0019-module-graph-without-cycles.md)); an id that another module's domain stores is a shared type in `BuildingBlocks.Domain/Identifiers/<Group>/` ([ADR-0020](docs/sdd/architecture/decisions/0020-shared-kernel-ids-across-modules.md)); folders follow aggregates and features (`Features/<Feature>/{Commands,Queries}/<UseCase>/`), never kinds of classes; a folder holds at most six code files, then splits by meaning into named subfolders, with no empty or wrapper folders, in `src/` and `tests/` alike (only EF `Migrations/` exempt; `FolderSizeTests`); the hosts hold only composition; business rules return typed errors (exceptions only for the unexpected, one global exception handler); every input has a FluentValidation validator with Ukrainian messages. Open items are its «Known deviations».
- [Standards](docs/sdd/standards/README.md) — stable rules for development, delivery, and verification.
- [API contract](docs/sdd/contracts/README.md) — `docs/sdd/contracts/openapi.json` is generated from the code on every build and is the only machine-readable contract; never write OpenAPI YAML by hand. Each endpoint carries `WithName` (unique camelCase operation id), `WithSummary`, `Produces<T>` and `ProducesProblem`; CI fails when the committed file differs from the code, and `OpenApiDocumentRulesTests` checks ids, summaries, typed reads and number types. brevi-web downloads this file from `master` and calls the API through a typed `openapi-fetch` client ([ADR-0015](docs/sdd/architecture/decisions/0015-openapi-generated-from-code.md)).
- [Specifications](docs/sdd/specs/README.md) — feature requirements, decisions, tasks, and completion evidence.
- [Implemented feature map](docs/sdd/features/README.md) — navigation by module, structure, and code entry points.
- [Contracts](docs/sdd/contracts/README.md) — public API behavior and contract synchronization.
- [Operations documentation](docs/sdd/operations/README.md) — startup, configuration, migrations, seed/jobs, and diagnostics.
- [Glossary](docs/product/glossary.md) — stable business terms.

Identify the module and affected documents from the request and code; do not assume another backend project uses the same implementation. `docs/sdd/` is the canonical backend documentation.

## Context search order

1. [Feature map](docs/sdd/features/README.md) → feature card → files from its "Code structure", "Tests", and "Data" lines.
2. Architecture and standards only for the specific rule in question.
3. Specifications hold decisions and history: open them only for acceptance IDs, a past decision, or a specification you are implementing. Do not search `docs/sdd/specs/`, code-audit, or evidence files for current behavior; the code wins.
4. Scope searches by path, for example `rg <term> src/Modules/<Module>` or `rg <term> tests/UnitTests`, not the whole repository.

For a new or substantially changed feature, update the [feature map](docs/sdd/features/README.md) under the [delivery rules](docs/sdd/standards/delivery-rules.md); do not document an internal detail again if it does not affect the map.

## Commands

| Purpose | Command | Cost |
| --- | --- | --- |
| Focused unit test | `dotnet test tests/UnitTests/UnitTests.csproj --filter <ClassOrName>` | fast |
| Architecture rules | `dotnet test tests/ArchitectureTests/ArchitectureTests.csproj` | fast |
| Focused integration test | `dotnet test tests/IntegrationTests/IntegrationTests.csproj --filter <ClassOrName>` | slow; needs a separate PostgreSQL through `BREVIERP_CATALOG_TEST_CONNECTION` |
| OpenAPI contract | `dotnet build src/Bootstrapper/Host.Api/Host.Api.csproj` regenerates `docs/sdd/contracts/openapi.json`; commit it with the endpoint change | fast |
| Documentation change | `git diff --check` and check the changed links | fast |
| Module and feature maps | `python3 tools/docs/check_module_maps.py`: every module, host, endpoint folder and feature card is on the [system map](docs/sdd/architecture/overview/system-map.md), [module map](docs/sdd/architecture/overview/modules.md) and [feature map](docs/sdd/features/README.md); a change that adds or renames one updates them in the same PR | fast |

Do not run a full `dotnet build`/`dotnet test BreviERP.sln`, all integration tests, or `Host.Seed` data commands unless the user asks; CI runs the full suite. A small fix that restores documented behavior needs no SDD, file-role map, or audit: fix it, run the focused test, and describe the change briefly.

## Agent mistakes

A weekly CI report measures first-pass CI of agent pull requests and lists steps that failed repeatedly ([agent quality](docs/sdd/operations/diagnostics/agent-quality.md)). When a step fails in two or more pull requests, add a guard (a rule here or a test) and record it in the error log of that page; do not just fix the one pull request.

## Task routing

| Task | Skill | Project rules |
| --- | --- | --- |
| Specify a new or changed feature | `$backend-feature-spec` | [Delivery rules](docs/sdd/standards/delivery-rules.md) |
| New capability outside existing modules, new module, or its DB schema | `$backend-feature-spec` | [Module rules](docs/sdd/standards/module-rules.md) |
| Implement an accepted specification | `$backend-feature-delivery` | [Delivery rules](docs/sdd/standards/delivery-rules.md) |
| Multiple agents at the user's explicit request | `$backend-feature-orchestrator` | [Specifications and dependencies](docs/sdd/specs/README.md) |
| Code audit / systemic remediation plan | `$backend-code-audit` / `$backend-remediation-plan` | [Architecture](docs/sdd/architecture/README.md) and [standards](docs/sdd/standards/README.md) |
| New admin page, endpoint or action (who may see or do it) | — | [«Права доступу» checklist](docs/sdd/architecture/security/authorization/roles-and-policies.md#new-feature-or-page-права-доступу-checklist): `AccessCatalog` entry, `access:<page>` policy, defaults |
| HTTP/API and external contracts | `$backend-api-contract-sync` | [Contracts](docs/sdd/contracts/README.md) |
| Operational jobs: catalogue import, pricing verification and activation | — | [Jobs overview](src/Jobs/README.md); run only through `Host.Seed`; runbooks in [data operations](docs/sdd/operations/data/migrations-and-seeding.md) |
| Find database tables and relationships | — | [Database map](docs/sdd/architecture/data-model/README.md): start with the tree, then read only the relevant owner's file |
| Database schema, migrations, and seed data | `$backend-database-change` | [Database rules](docs/sdd/standards/database-rules.md) and [data operations](docs/sdd/operations/data/migrations-and-seeding.md) |
| Queries and N+1, indexes and search, transactions, concurrency, migration method | — | [Database rules](docs/sdd/standards/database-rules.md): what, where and how; every audit checks each section |
| Double submit, retries, outbox and webhook handlers, imports (what a repeat does) | — | [Idempotency rules](docs/sdd/standards/idempotency-rules.md): decision table, `requestId` pattern, audit of every write operation |
| Rate limits: a new public, expensive, or credential endpoint; tuning limits | — | [Rate limit rules](docs/sdd/standards/rate-limit-rules.md): decision per endpoint, policy table, configuration, edge layer |
| Verify changes / hand off for review | `$backend-change-verification` / `$backend-pr-handoff` | [Testing rules](docs/sdd/standards/testing-rules.md) |
| Differences between code and documentation | `$backend-docs-sync` | [Standards index](docs/sdd/standards/README.md) and [feature map](docs/sdd/features/README.md) |

## Process priority

The user's direct request and this repository's rules define the scope of work. For feature specification, implementation, and verification, use the relevant `backend-*` skills and project documents as the primary process. Apply additional skills only for a needed method; they do not add repeated approval, mandatory agents, a worktree, or a separate TDD cycle on top of the project process. Run checks and tests according to this repository's rules and the task requirements.

## Scope and verification

Complete all ready tasks within the agreed feature, phase, scenario, or task scope without a separate instruction for each file; stop at the scope boundary, an unresolved product decision, or a concrete blocker. The detailed procedure is in the [delivery rules](docs/sdd/standards/delivery-rules.md). Choose checks according to the [testing rules](docs/sdd/standards/testing-rules.md) and the configuration of affected projects. For new identifiers, read the [ID strategy](docs/sdd/standards/identifier-strategy.md).

**Rate limits:** every endpoint gets a written rate limit decision in its SDD: the global soft limit is enough for a cheap signed-in call; anonymous, upload, import/sync/report/export, credential, and message-sending endpoints name a policy with `RequireRateLimiting` ([rate limit rules](docs/sdd/standards/rate-limit-rules.md)); `RateLimitCoverageTests` and the endpoint snapshot enforce it.

**Idempotency:** a repeated request or message must not do the work twice. Creates of money, stock, orders, numbered documents, КП and e-mails, public site requests, and anything that sends a message outside take a `requestId` saved in the same transaction under a unique index (stock commands an `OperationId`); a repeat returns the first result and a racing copy is caught, never 500; outbox handlers, Telegram webhooks, the scheduler, and imports check state, dedupe, or upsert before acting ([idempotency rules](docs/sdd/standards/idempotency-rules.md)).

**Working with the database:** reads use `AsNoTracking` or a projection; no query or `SaveChanges` inside a loop; one `SaveChanges` per command (repositories never save on their own); search splits the input into words, each an escaped `ILIKE` on a column with a `gin_trgm_ops` index; shared state has a named race guard (conditional `UPDATE`, row version, or lock) and every idempotency key a unique index; migrations are a separate step before the deploy and stay compatible with the previous release ([database rules](docs/sdd/standards/database-rules.md)).

For `Host.Seed`, migrations, and other actions that change database state, check the [project procedure](docs/sdd/operations/data/migrations-and-seeding.md) and the permitted environment.

Make commits, push, create a branch or PR, or take other actions that change remote state only at the user's direct request. Preserve unrelated working-tree changes. All links here point only to files in this repository; skills are available globally by name, and this repository has no local copies.

## Branch names

Every feature or fix is a new branch from `master` named `<type>/<short-kebab-description>`: types `feat`, `fix`, `hotfix`, `refactor`, `perf`, `docs`, `test`, `chore`; English, 3–6 words; for example `feat/site-order-1c-link`; the same name in every repository of one feature; no `claude`, hashes or dates. The `Branch name` workflow checks it on every pull request; details in [delivery rules](docs/sdd/standards/delivery-rules.md#branch-names).

**Authorship:** Commits, merge and squash commits, and pull request descriptions carry no AI attribution: no `Co-Authored-By`, no `Claude-Session`, and no "Generated with Claude Code" line. The author and committer is the repository owner only (Weretik).

**Commit and PR titles:** every commit, pull request title and squash commit follows Conventional Commits `<type>(<scope>): <description>`: English, an optional lowercase scope (module or app), the description starting with a lowercase letter, no trailing period, at most 72 characters; types `feat`, `fix`, `refactor`, `perf`, `docs`, `test`, `chore`, `ci`, `build`; for example `fix(catalog): keep the category filter after reload`. The squash merge takes the PR title as the commit message, and the `PR title` workflow checks it on every pull request.
