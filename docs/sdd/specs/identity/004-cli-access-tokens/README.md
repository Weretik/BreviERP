# CLI-001 Personal access tokens for the admin CLI

**Status:** accepted 2026-12-15 (D3 chosen by the owner); backend implemented 2026-12-17 (TS-01…TS-09), feature card [CLI access tokens](../../../features/identity/cli-access-tokens.md). **Module:** Identity (new table `identity.access_tokens`). **Consumer:** the Brevi admin CLI and its domain skill (stage 3), brevi-web «Мій кабінет → Токени CLI» (stage 2), «Користувачі» (CLI access switch). **Source:** owner request 2026-12-14 (thread «Внедрить управление админкой Brevi через CLI»), method «CLI + domain skill» (obsidian AI decision D61). **Decision record:** [ADR-0026](../../../architecture/decisions/0026-personal-access-tokens-for-the-cli.md).

## Goal

The director and the owner (as the developer) control the admin from a terminal: an agent with a shell runs the Brevi CLI, which calls the same API as the admin with a personal access token instead of the session cookie. Nobody else can do it.

- **Given** the director allowed CLI access to a person, **when** that person creates a token in «Мій кабінет» and puts it in `BREVI_TOKEN`, **then** the CLI calls the API with the person's own rights from «Права доступу».
- **Given** a token leaked, **when** its owner or the director revokes it, **then** the next call with it gets 401, and the browser session keeps working.

## Scope

In: the token aggregate and table; the token sign-in scheme; create, list and revoke own tokens; the director's per-person CLI access switch; the director revoking anyone's token; tests; documentation of how to use the CLI. Stage 2 (brevi-web pages) and stage 3 (the CLI and the skill) are listed for the plan and specified in their own changes.

Out: scopes narrower than the person's rights (revisit per ADR-0026); device sign-in through the browser; OAuth for remote MCP clients (ADR-0024); any change of existing endpoints.

## Decisions

| ID | Decision |
| --- | --- |
| D1 | Sign-in with `Authorization: Bearer brv_<43 base64url chars>` (32 random bytes). A policy scheme sends a request with that header to the token scheme and every other request to the cookie scheme ([ADR-0026](../../../architecture/decisions/0026-personal-access-tokens-for-the-cli.md)). |
| D2 | The token handler builds the same claims as a cookie sign-in (`AppUserClaimsPrincipalFactory`) plus claim `auth_method=token` and the token id, so `access:<page>` policies and role checks work unchanged and logs can tell token calls apart. |
| D3 | CLI access is per person, not per role (owner, 2026-12-15): a switch «Доступ через CLI» on the person's card in «Користувачі», changed only by the director; the director always has it. Reason: rights are per role, so a role-level right would reach every Admin. Rejected: a page `cli-access` in «Права доступу» (role-level, reaches the whole role). |
| D4 | The database keeps the SHA-256 hash of the token (unique index), the first 8 characters after `brv_` for display, a name (1–60 characters), created, expires, last used and revoked times. The plain token is returned once, by the create call. |
| D5 | Expiry is chosen at create from 7, 30 or 90 days (default 30); no token lives longer than 90 days. A person has at most 5 active tokens (409 on the sixth). |
| D6 | A token is accepted only while it is not revoked, not expired, its owner exists, is not blocked or locked out, and still has CLI access (D3). Removing CLI access or blocking the person stops all their tokens at once, without revoking each. |
| D7 | Token management (create, list, revoke own; the director's list and revoke of anyone's; the CLI access switch) accepts only the cookie session: a token cannot make or extend tokens. |
| D8 | `last used` is written at most once per hour per token, by one conditional `UPDATE … WHERE last_used_at IS NULL OR last_used_at < now - 1h`, so a busy CLI does not write on every call and two parallel calls do not conflict. |
| D9 | Creating and revoking a token and changing CLI access go to «Журнал дій» (ADR-0016) without the token value. Owner 2026-12-17: every change made through the CLI, in any module, is marked in «Журнал дій» as the person's agent («Ім'я (агент)»): the token sign-in adds `auth_method=token`, the actor carries `ViaAgent`, the entry stores it. |

## Scenarios

| ID | Scenario | Result |
| --- | --- | --- |
| SC-01 | A person with CLI access creates a token with a name and 30 days | 201 with the plain token once, its prefix, name and expiry |
| SC-02 | A person without CLI access creates a token | 403 |
| SC-03 | A request signed with a token reads a page the person may see | 200, same answer as with the cookie |
| SC-04 | A token request to a page the person may not see | 403 |
| SC-05 | Unknown, expired or revoked token, or a token of a blocked person or one without CLI access | 401, no detail of which |
| SC-06 | A token request that changes data without a CSRF header | passes CSRF (no session cookie); rights decide |
| SC-07 | A token-signed call to create, list or revoke tokens | 401 (cookie only, D7) |
| SC-08 | The person lists own tokens | name, prefix, created, expires, last used, revoked; never the token or hash |
| SC-09 | The person revokes own token; revokes it again | 204 both times (state check) |
| SC-10 | The director turns off a person's CLI access | the person's next token call gets 401 |
| SC-11 | The sixth active token | 409 |

## Design

### HTTP contract

| Method and route | operationId | Access | Rate limit | Repeat |
| --- | --- | --- | --- | --- |
| `GET /api/profile/access-tokens` | `getMyAccessTokens` | `OwnProfile`, cookie only | global (cheap signed-in read) | read |
| `POST /api/profile/access-tokens` | `createMyAccessToken` | `OwnProfile` + CLI access, cookie only | `AuthLogin` (a credential is issued) | a repeat makes a second token; the admin's pending lock prevents a double click, the limit of 5 bounds it; no `requestId` (not money, stock, documents or messages) |
| `DELETE /api/profile/access-tokens/{id}` | `revokeMyAccessToken` | `OwnProfile`, own token only (404 otherwise), cookie only | global | state check: already revoked → 204 |
| `GET /api/admin/users/{id}/access-tokens` | `getStaffAccessTokens` | director only, cookie only | global | read |
| `DELETE /api/admin/users/{id}/access-tokens/{tokenId}` | `revokeStaffAccessToken` | director only, cookie only | global | state check |
| `PUT /api/admin/users/{id}/cli-access` | `setStaffCliAccess` | director only, cookie only | global | target value (`{ allowed: bool }`), not a toggle |

Errors through the shared `Result` → ProblemDetails mapping. Validation (FluentValidation, Ukrainian messages): name 1–60 characters, not blank; lifetime one of 7, 30, 90.

### Domain (DDD)

- Aggregate root `AccessToken : IAggregateRoot` in `Identity.Domain/AccessTokens/`, typed id `AccessTokenId(Guid)` (Identity-only, so it stays in the module), owner `UserId` from the shared kernel.
- Value objects as `readonly record struct`: `AccessTokenHash` (64 hex chars), `AccessTokenPrefix` (8 chars), `AccessTokenLifetime` (7, 30 or 90 days).
- `AccessToken.Create(owner, name, hash, prefix, lifetime, now)` → `Result<AccessToken>`; `Revoke(now)` (no-op when revoked); `IsActiveAt(now)`; `MarkUsed` is not a domain method: D8 is a set-based update in the repository.
- Errors in `AccessTokens/Errors/AccessTokenErrors.cs`. The plain token is made in Application by `IAccessTokenGenerator` (port; Infrastructure uses `RandomNumberGenerator`), never kept.
- CLI access (D3) is a column `cli_access_allowed` on the existing Identity user (Infrastructure `AppUser`), changed by a command of «Користувачі» like blocking.

### CQRS

Commands `CreateAccessToken`, `RevokeAccessToken`, `RevokeStaffAccessToken`, `SetStaffCliAccess` go through the aggregate (or `AppUser` for the switch). Queries `GetMyAccessTokens`, `GetStaffAccessTokens` read a projection with `AsNoTracking`, never load the aggregate. The token handler reads one projection by hash.

### Data

Table `identity.access_tokens`: `id uuid pk`, `user_id int not null`, `name varchar(60)`, `token_hash char(64) not null`, `token_prefix char(8)`, `created_at`, `expires_at`, `last_used_at null`, `revoked_at null`. Indexes: unique `(token_hash)`; `(user_id, revoked_at, expires_at)` for the list and the count of active tokens. Foreign key to `identity."AspNetUsers"` inside the same schema, cascade delete with the user. Column `identity."AspNetUsers".cli_access_allowed boolean not null default false`. One migration, additive (expand only); the previous release ignores both. Rollback: the previous image runs unchanged; the table stays unused. Each command makes one `SaveChanges`. Race of the 5-token limit: two parallel creates may both pass the count; accepted (at worst 6 tokens), documented, no lock.

### Security and operations

- Token value never in logs, traces, the activity log or errors; the handler logs `token_id` and `user_id` on 401 at debug level only.
- Personal data: none new (the name is chosen by the person).
- Rate limit: a failed token call counts against the global limit per IP; `createMyAccessToken` uses `AuthLogin`.
- Quality targets: a token check adds one indexed lookup to a request; inside the system default of the [quality targets](../../../architecture/overview/quality-targets.md).
- Cost: none.

### Planned files

| Layer | Path | Responsibility | State |
| --- | --- | --- | --- |
| Domain | `Identity.Domain/AccessTokens/AccessToken.cs` | aggregate root, create, revoke, active check | planned |
| Domain | `Identity.Domain/AccessTokens/ValueObjects/` (`AccessTokenId`, `AccessTokenHash`, `AccessTokenPrefix`, `AccessTokenLifetime`) | typed id and value objects | planned |
| Domain | `Identity.Domain/AccessTokens/Errors/AccessTokenErrors.cs` | typed errors | planned |
| Application | `Features/AccessTokens/Commands/{CreateAccessToken,RevokeAccessToken,RevokeStaffAccessToken}/` | command, handler, validator | planned |
| Application | `Features/Users/Commands/SetStaffCliAccess/` | the director's switch | planned |
| Application | `Features/AccessTokens/Queries/{GetMyAccessTokens,GetStaffAccessTokens}/` | read projections | planned |
| Application | `Abstractions/AccessTokens/{IAccessTokenRepository,IAccessTokenReadRepository,IAccessTokenGenerator}.cs` | ports | planned |
| Infrastructure | `Persistence/Configurations/AccessTokens/AccessTokenConfiguration.cs`, `Persistence/Repositories/AccessTokenRepository.cs` | mapping, repository, D8 update | planned |
| Infrastructure | `Integrations/AspNetIdentity/AccessTokens/{AccessTokenAuthenticationHandler,AccessTokenDefaults,AccessTokenGenerator}.cs` | the scheme, its name, random tokens | planned |
| Infrastructure | `DependencyInjection/IdentityAuthenticationExtensions.cs` | adds the token scheme and the policy scheme | changed |
| Api | `Endpoints/AccessTokens/{GetMyAccessTokens,CreateMyAccessToken,RevokeMyAccessToken}/`, `Shared/AccessTokenResponse.cs` | own token endpoints under `api/profile/access-tokens` (one feature folder per the Api layout rule) | done |
| Api | `Endpoints/Users/{SetStaffCliAccess,GetStaffAccessTokens,RevokeStaffAccessToken}/` | director endpoints | done |
| Api | `DependencyInjection/IdentityAuthorizationExtensions.cs` | policies `CookieSessionOnly` (D7) and `Director` | changed |

Folders above six files split by meaning (folder axiom); `Endpoints/Profile` and `Endpoints/Users` already hold use-case folders.

## Stages

| Stage | Scope | Repository |
| --- | --- | --- |
| 1 | This spec: tokens, scheme, endpoints, migration, tests, docs | BreviERP |
| 2 | «Мій кабінет → Токени CLI», switch «Доступ через CLI» and tokens on the person's card | brevi-web |
| 3 | The Brevi CLI over `openapi.json`, its domain skill, «How to use the CLI» guide | to decide in stage 3 |

## Tasks

| ID | Task | Depends on |
| --- | --- | --- |
| EN-01 | Owner accepts D3 and ADR-0026 (D3 done 2026-12-15) | — |
| TS-01 | Red: domain tests of `AccessToken` (create, lifetime, revoke twice, active check) | EN-01 |
| TS-02 | Green: aggregate, value objects, errors | TS-01 |
| TS-03 | Red → Green: commands, queries, validators (unit) | TS-02 |
| TS-04 | Red → Green: token handler (unit: each 401 case of SC-05, claims equal to the cookie's) | TS-02 |
| TS-05 | Persistence: configuration, repository, migration `AddAccessTokens` | TS-03 |
| TS-06 | Endpoints, OpenAPI regenerated; host API tests SC-03, SC-04, SC-06, SC-07, SC-11 | TS-04, TS-05 |
| TS-07 | Activity log entries (D9) | TS-06 |
| TS-08 | Docs: feature card, feature map, module map, data model, roles and policies, rate limit table, C4 container (terminal agent as a client), ADR-0026 accepted | TS-06 |
| TS-09 | Backend audit (`backend-code-audit`) | TS-08 |

## Traceability

| Decision | Scenarios | Tests |
| --- | --- | --- |
| D1, D2 | SC-03, SC-04 | handler unit tests, host API tests |
| D3, D6 | SC-02, SC-05, SC-10 | handler unit tests, `SetStaffCliAccess` tests |
| D4, D5 | SC-01, SC-08, SC-11 | domain and command tests |
| D7 | SC-07 | host API tests |
| D8 | — | repository integration test |
| D9 | — | activity log unit test |
