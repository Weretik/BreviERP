# Deals schema

Code model reviewed 2026-12-13. `Deals.Infrastructure.Persistence.DealsDbContext` owns schema `deals`; migration history is `deals.__EFMigrationsHistory`. Migration `InitialDeals` creates the tables ([DEAL-001](../../specs/deals/001-deals-from-keepincrm/README.md)); `AddDealEditing` adds the request key and the KeepinCRM sync version ([DEAL-002](../../specs/deals/002-deal-create-edit/README.md)). No foreign keys to other schemas: the client is the public id of a Counterparties customer, kept with its name.

| Table | Identity / relationships / purpose |
| --- | --- |
| Deals | PK Id (UUID v7). Title (≤ 500), CustomerPublicId (Crm client public id, no FK) + CustomerName, ResponsibleName, FunnelName, StageName, Result (≤ 300 each), Total numeric(18,2) + Currency (3 letters), Comment, OpenedAt, ClosedAt, CreatedAt, UpdatedAt, Version (concurrency token). «Нова угода»: RequestId (unique where not null) + RequestHash (64). KeepinCRM import (temporary): KeepinCrmAgreementId (unique where not null; the upsert key), KeepinCrmUpdatedAt and KeepinCrmSyncedVersion (Version after the last import; another Version means changed in Brevi, not refreshed). Generated SearchText (title and client name) with a `gin_trgm_ops` index; indexes (OpenedAt desc, Id desc), (StageName, OpenedAt desc), (CustomerPublicId, OpenedAt desc) |
| DealLines | PK Id. FK DealId → Deals (cascade). Position, Title (≤ 500), Sku (≤ 100), Quantity numeric(18,3), Price and Total numeric(18,2). Index (DealId, Position); replaced as a whole when the deal's lines change |
