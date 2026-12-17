# ADR-0026: Personal access tokens are a second sign-in scheme, for the admin CLI only

**Status:** accepted 2026-12-15, implemented 2026-12-17 · **Date:** 2026-12-15 · **Owner:** Виталий (project owner) · **Amends:** [ADR-0003](0003-cookie-session-behind-proxy.md) (cookie session is no longer the only scheme) · **Feature:** [CLI-001](../../specs/identity/004-cli-access-tokens/README.md)

## Context

The owner wants to control the Brevi admin from a terminal: an agent with a shell (Claude Code) runs a small CLI over the API, guided by a domain skill (the «CLI + domain skill» method, obsidian AI decision D61). Today the API has one sign-in scheme, the HttpOnly session cookie with a CSRF cookie and header ([ADR-0003](0003-cookie-session-behind-proxy.md), `Identity.Infrastructure/DependencyInjection/IdentityAuthenticationExtensions.cs`). A program in a terminal is not a browser: to use the cookie it would have to send the password, keep the cookie in a file and copy the CSRF value into a header by hand. The password would pass through the terminal where the agent works, and the stored session would be a full admin sign-in with no way to tell it apart or revoke it alone.

Only two people may use the CLI: the business owner (the director) and the owner as the developer.

## Decision drivers

1. **No password in the terminal:** the agent never sees a password.
2. **Revocable alone:** one credential can be cut off without signing anyone out of the browser or changing a password.
3. **Same rights:** a CLI call gets exactly the rights the person has on «Права доступу», checked by the same policies; no endpoint changes.
4. **Narrow audience:** only the people the director allows, by person, not by role.
5. **Reusable later:** the next steps of the owner's plan (MCP, agents) can build on it.

## Options considered

| Option | Meets the drivers | Main risk |
| --- | --- | --- |
| **A. Personal access token (`Authorization: Bearer brv_…`), stored as a hash, with expiry and revoke** | 1 ✅ 2 ✅ 3 ✅ 4 ✅ 5 ✅ | new security code in Identity; needs careful tests |
| B. The CLI signs in with the password and keeps the cookie | 1 ❌ 2 ❌ 3 ✅ 4 ⚠️ 5 ❌ | the password and a full session live in the terminal |
| C. Device sign-in through the browser (like `gh auth login`) | 1 ✅ 2 ✅ 3 ✅ 4 ✅ 5 ✅ | the largest piece of work; still needs the tokens of A underneath |
| D. JWT issued by the API | 1 ✅ 2 ⚠️ 3 ✅ 4 ✅ 5 ✅ | a signed token cannot be revoked before it expires without a deny list, which is option A again |

The owner chose A on 2026-12-14. C can be added on top of A later without changing it.

## Decision

**Option A.**

- **Scheme.** Identity registers a second authentication scheme, `AccessToken`, next to the cookie, and a policy scheme that picks one per request: a request whose `Authorization` header starts with `Bearer brv_` uses the token scheme, every other request the cookie scheme as today. The token handler builds the same `ClaimsPrincipal` as a cookie sign-in (`AppUserClaimsPrincipalFactory`), so every `access:<page>` policy and business role check works unchanged.
- **Token.** `brv_` + 32 random bytes (base64url). The server shows it once; the database keeps only its SHA-256 hash (the value is random and long, so a slow password hash is not needed) and a short prefix for display. Every token has an expiry (at most 90 days), a name, `last used` and a revoke time.
- **Who.** A token is accepted only while its owner exists, is not blocked and has CLI access. CLI access is given per person by the director; the director has it always. A token cannot create or revoke tokens: token management accepts only the cookie session.
- **CSRF.** Not needed for token calls: a browser never adds an `Authorization` header by itself. `CookieCsrfMiddleware` already skips requests without the session cookie.
- **Where.** The token is an aggregate of Identity (`Identity.Domain/AccessTokens/`), its table is in the `identity` schema, the handler is in `Identity.Infrastructure/Integrations/AspNetIdentity/AccessTokens/`. No other module changes.

## Consequences

- **Better:** the CLI and later agent tools sign in without a password; one leaked token is revoked in one click; the audit trail shows token use apart from browser use.
- **Worse / accepted cost:** a second scheme in security-critical code; one more table; a request with a token reads the token row (one indexed lookup).
- **Follow-up:** C4 container diagram gains the owner's terminal agent as a client of the API; the rate limit rules note that a failed token counts against the global limit.

## How it is checked

- Unit tests of the aggregate (create, expiry, revoke) and of the handler (wrong prefix, unknown hash, expired, revoked, blocked user, no CLI access → 401; valid → same claims as the cookie).
- Host API tests: a token call passes `access:<page>` only with the person's rights; token management refuses a token-signed request; a token call needs no CSRF header.
- Architecture tests stay green: the handler lives in Identity Infrastructure; no other module references it.

## Revisit when

- Someone other than the two named people needs the CLI (then scopes per token, not only per person).
- A remote MCP client needs sign-in (OAuth 2.1 per [ADR-0024](0024-ai-adapters-mcp-project-and-model-clients.md)); it may reuse the token store.
