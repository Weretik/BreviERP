# Platform 006: MCP server (plan)

**Status:** planned, not started; there was no MCP plan for Brevi before this page. **Modules:** a new MCP host over existing modules (Catalog, Quotes, Warehouse, Leads, Production), Identity (sign-in), ActivityLog.

This page is the plan only. Each step becomes its own specification before implementation, and the lasting choices (the host, the sign-in for the connector, the interface) get an ADR with a C4 update when they are made.

## Goal

Let the owner and staff ask Claude about the business and prepare work from the chat: fabric shortages, open production orders, new leads, the status of a КП, a draft of a КП. The model is paid by the person's own Claude subscription; Brevi pays no AI bill for this. (Brevi's own AI features, [«Налаштування ШІ»](../../ai/001-ai-settings/README.md), are separate.)

## Principles

- The MCP endpoint is one more host with composition only; tools call module commands and queries through their `Contracts` ([ADR-0006](../../../architecture/decisions/0006-module-contracts.md)). Rules and validation are not copied.
- Rights are the signed-in person's, through the existing «Права доступу» (`access:<page>` policies): a tool is allowed only where the same page is allowed. No service account with full rights. claude.ai connectors need OAuth; the cookie session of the admin does not work there, so the sign-in choice is the first open question of step 1.
- Reads first. Writes only as drafts (for example a КП draft) that a person confirms in the admin; nothing changes money, stock or statuses directly.
- Every tool call goes to the «Журнал дій» (who, tool, when, result, client).
- Own rate limit policy for the endpoint and a written idempotency decision per write tool ([rate limit rules](../../../standards/rate-limit-rules.md), [idempotency rules](../../../standards/idempotency-rules.md)).

## Steps

| Step | What |
| --- | --- |
| 1 | Specification: tools, rights mapping, sign-in, audit, rate limit, hosting on Cloud Run, ADR, C4 |
| 2 | Read-only tools: fabric shortages, production orders, leads, КП list and status |
| 3 | Draft tools: a КП draft with the requestId pattern |
| 4 | **MCP Apps** (below) |
| 5 | Audit, feature card, maps |

## Step 4: MCP Apps

[MCP Apps](https://github.com/modelcontextprotocol/ext-apps) is an official MCP extension (stable specification 2026-01-26): a tool points to a small HTML page (`ui://` resource) that Claude shows in a sandbox inside the chat, and the page can call the server's tools. It is free and open (Apache 2.0); the cost is one view per screen, tests and a security review.

Planned views:

| View | Why a page and not text |
| --- | --- |
| **КП draft preview**: lines, prices and the total, with «Підтвердити» that saves the draft for the admin | a person checks numbers in a table and confirms with one press |
| **Fabric shortages table** with sorting by shortage | the long list is easier to scan than text |

Conditions:

- Each tool keeps a text result and the server returns text for clients without MCP Apps.
- No network access for the page (empty CSP); data is shown with `textContent`; the page calls tools only with the person's own token; a tool meant only for the page is hidden from the model.
- Texts in the page are Ukrainian; prices and totals come from the backend, never calculated in the page.
- The .NET package `ModelContextProtocol.Extensions.Apps` is experimental: pin the version and record it in the ADR.
- Tests: page logic with a fake host, server tests for `_meta.ui` and the text fallback, one manual check in Claude with the date written down. Whether Claude renders a page for a self-added custom connector is not confirmed in Anthropic's announcement: test a small view first.

Knowledge base: obsidian `AIIntegration` decision D56.
