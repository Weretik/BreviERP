# `identity` — Identity Module Data

**Source:** [Identity snapshot](../../../../src/Modules/Identity/Identity.Infrastructure/Identity.Infrastructure/Persistence/Migrations/AppIdentityDbContextModelSnapshot.cs), verified 2026-10-21. [Back to database map](README.md) · [session feature](../../features/identity/session.md).

| Table | PK | Purpose |
| --- | --- | --- |
| `AspNetUsers` | `Id` | Users and credentials; `cli_access_allowed` is «Доступ через CLI» (the director always has it, CLI-001 D3). |
| `AspNetRoles` | `Id` | Roles and access levels. |
| `AspNetUserRoles` | `UserId`, `RoleId` | Role assignments. |
| `AspNetUserClaims` | `Id` | User claims (`UserId` FK). |
| `AspNetRoleClaims` | `Id` | Role claims (`RoleId` FK). |
| `AspNetUserLogins` | `LoginProvider`, `ProviderKey` | External logins (`UserId` FK). |
| `AspNetUserTokens` | `UserId`, `LoginProvider`, `Name` | User tokens (`UserId` FK). |
| `DataProtectionKeys` | `Id` | ASP.NET Core Data Protection keys that sign the session cookie; shared by all API instances. |
| `access_tokens` | `id` | Personal access tokens of the admin CLI ([CLI-001](../../specs/identity/004-cli-access-tokens/README.md)): owner `user_id` (FK to `AspNetUsers`, cascade), name, SHA-256 `token_hash` (unique, the token itself is never stored), 8-character `token_prefix` shown in lists, `created_at`, `expires_at`, `last_used_at` (at most once an hour), `revoked_at`. Index (`user_id`, `revoked_at`, `expires_at`) counts a person's working tokens. |
| `OutboxMessages` | `Id` | The module's outbox (ADR-0016): «Журнал дій» messages of CLI tokens and the CLI-access switch ([CLI-001](../../specs/identity/004-cli-access-tokens/README.md) D9). Filtered index on `CreatedAt` of unsent rows. |
| `role_access` | `role_id` | «Права доступу»: saved rights of a role (page → action flags, `jsonb`), `version` for stale-save checks, who and when; FK to `AspNetRoles` with cascade. No row: built-in defaults. A role made on the page has `AspNetRoles.Scope = custom`. [ACC-001](../../specs/identity/002-access-rights/README.md) |

```mermaid
erDiagram
    AspNetUsers ||--o{ AspNetUserRoles : "UserId FK"
    AspNetRoles ||--o{ AspNetUserRoles : "RoleId FK"
    AspNetUsers ||--o{ AspNetUserClaims : "UserId FK"
    AspNetRoles ||--o{ AspNetRoleClaims : "RoleId FK"
    AspNetUsers ||--o{ AspNetUserLogins : "UserId FK"
    AspNetUsers ||--o{ AspNetUserTokens : "UserId FK"
    AspNetRoles ||--o| role_access : "role_id FK"
    AspNetUsers ||--o{ access_tokens : "user_id FK"
```
