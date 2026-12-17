# CLI access tokens

**Module:** identity. **Specification:** [CLI-001](../../specs/identity/004-cli-access-tokens/README.md), decision [ADR-0026](../../architecture/decisions/0026-personal-access-tokens-for-the-cli.md).

The admin CLI (brevi-web `apps/brevi-cli`) and an agent in a terminal (Claude Code, Codex) call the API with a personal access token instead of the session cookie. A person makes a token in «Мій кабінет → Токени CLI»; the token carries exactly the person's roles and «Права доступу». Only people whose «Доступ через CLI» the director turned on in «Користувачі» may make or use one; the director always may.

## Rules

- Token: `brv_` + 43 base64url characters (32 random bytes). Shown once on create; the database keeps its SHA-256 hash and the first 8 characters for lists. Lifetime 7, 30 (default) or 90 days; at most 5 working tokens per person (409 on the sixth).
- Sign-in: `Authorization: Bearer brv_…` goes to the `AccessToken` scheme through the policy scheme `CookieOrAccessToken`. It works while the token is not revoked or expired, the owner is not blocked and has «Доступ через CLI»; the claims equal the owner's cookie session. Any failure is one plain 401. «Last used» is written at most once an hour by one conditional `UPDATE`.
- A request signed in with a token never reaches token management or the CLI-access switch: those endpoints carry `CookieSessionOnly` (401 to a token).
- Own tokens: `GET|POST /api/profile/access-tokens`, `DELETE /api/profile/access-tokens/{id}` (`getMyAccessTokens`, `createMyAccessToken`, `revokeMyAccessToken`; policies `OwnProfile` + `CookieSessionOnly`; create is rate-limited by `AuthLogin` and answers 403 without «Доступ через CLI»). Revoking twice changes nothing.
- Director: `PUT /api/admin/users/{userId}/cli-access` (`setStaffCliAccess`), `GET /api/admin/users/{userId}/access-tokens`, `DELETE /api/admin/users/{userId}/access-tokens/{tokenId}` (policies `Director` + `CookieSessionOnly`); the staff list carries `cliAccessAllowed`. Turning access off stops every token of that person at the next request; the tokens stay listed.
- «Журнал дій» (D9): a made token («Токен CLI», its name and lifetime), a revoked one, and the «Доступ через CLI» switch of a staff member (field «Доступ через CLI»: вимкнено → увімкнено) are entries; the token value and prefix never are. Identity writes them through its own outbox (`identity.OutboxMessages`, ADR-0016); `AppUser` keeps its events like `DomainEventSource` because ASP.NET Identity owns its base class. The switch also writes the log line `AUDIT: Staff account {UserId} CLI access set to …`.
- Agent mark (D9, owner 2026-12-17): the token scheme adds the claim `auth_method=token` (`SignInClaims` in BuildingBlocks), `HttpCurrentActor` turns it into `Actor.ViaAgent`, and every «Журнал дій» entry of any module made through the CLI carries `viaAgent: true`; the admin shows the person as «Ім'я (агент)».

## Code structure

```text
src/Modules/Identity/
├── Identity.Domain/Identity.Domain/AccessTokens/       # AccessToken (aggregate root), AccessTokenId, Hash, Prefix, Lifetime, errors
│   └── Events/                                         # AccessTokenRecorded + AccessTokenAction, CliAccessChanged
├── Identity.Application/Identity.Application/
│   ├── Abstractions/AccessTokens/                      # IAccessTokenRepository, IAccessTokenReadRepository, IAccessTokenGenerator, ICliAccess
│   ├── Features/AccessTokens/Commands/                 # CreateAccessToken, RevokeAccessToken, RevokeStaffAccessToken
│   ├── Features/AccessTokens/Queries/                  # GetMyAccessTokens, GetStaffAccessTokens
│   ├── Features/Users/Commands/SetStaffCliAccess/
│   └── Features/Activity/EventHandlers/AccessTokenActivity.cs  # how tokens and the switch read in «Журнал дій»
├── Identity.Infrastructure/Identity.Infrastructure/
│   ├── Integrations/AspNetIdentity/AccessTokens/       # AccessTokenAuthenticationHandler, AccessTokenSignIn, AccessTokenFormat,
│   │                                                   # AccessTokenGenerator, CliAccess, AccessTokenDefaults
│   ├── Persistence/Configurations/AccessTokens/        # EF mapping of identity.access_tokens
│   ├── Persistence/Repositories/AccessToken*Repository.cs
│   ├── Persistence/Configurations/Users/AppUser.cs     # SetCliAccess raises CliAccessChanged
│   └── Persistence/Migrations/…_AddAccessTokens.cs, …_AddIdentityOutbox.cs
└── Identity.Api/Identity.Api/
    ├── Endpoints/AccessTokens/                         # /api/profile/access-tokens: GetMy, CreateMy, RevokeMy
    └── Endpoints/Users/{SetStaffCliAccess,GetStaffAccessTokens,RevokeStaffAccessToken}/
```

## Tests

- Unit: `tests/UnitTests/Identity/AccessTokens/` (aggregate, token format, create/revoke/list handlers, director-only staff handlers, `AccessTokenActivityTests` for the journal entries); the agent mark in `tests/UnitTests/ActivityLog/Recording/`. Focused run: `dotnet test tests/UnitTests/UnitTests.csproj --filter FullyQualifiedName~UnitTests.Identity.AccessTokens`.
- Integration: `tests/IntegrationTests/Identity/AccessTokens/` (`AccessTokenSignInApiTests`: every 401 case, same rights as the cookie; `AccessTokenManagementApiTests`: make, list, revoke, a token cannot manage tokens, 403 without CLI access, 409 on the sixth, director-only switch). Needs `BREVIERP_CATALOG_TEST_CONNECTION`.

## Data

`identity.access_tokens` and `identity."AspNetUsers".cli_access_allowed`, migrations `AddAccessTokens`, `AddIdentityOutbox`; the agent mark is `activity_log.ActivityEntries.ViaAgent` ([data model](../../architecture/data-model/identity.md)).

## Related sources

[OpenAPI](../../contracts/openapi.json), [roles and policies](../../architecture/security/authorization/roles-and-policies.md#sign-in-schemes), [own profile](own-profile.md), [staff accounts](staff-accounts.md); the CLI and its agent skill live in brevi-web (`docs/features/cli/brevi-cli.md`).
