# ADR-0023: Clients and suppliers live in one module, Counterparties

**Status:** accepted; release 2 (contract) done 2026-12-16 · **Date:** 2026-12-09 · **Owner:** Виталий (project owner) · **Extends:** [ADR-0001](0001-modular-monolith.md), [ADR-0006](0006-module-contracts.md), [ADR-0019](0019-module-graph-without-cycles.md), [ADR-0020](0020-shared-kernel-ids-across-modules.md)

## Context

Clients (`Customer` with contacts, channels, external identities and the mutation journal) were part of Crm, and suppliers (`Supplier`) part of Reference. Both come from KeepinCRM through two separate integrations and option sections, and the admin shows them together as «Контрагенти» with client and supplier cards ([CARD-001](../../specs/crm/008-counterparty-cards/README.md)). Crm also owns КП, leads, tasks and site requests; Reference owns fabrics, accessories, operations and pricing parameters. Every change to the cards or the KeepinCRM sync touched two modules that otherwise have nothing in common, and Accounting, Production, Purchasing and Warehouse depended on both only to read names.

## Options

1. **Keep them where they are.** Rejected: two owners of one context, two KeepinCRM integrations, and Crm and Reference grow with data they do not need.
2. **Move suppliers into Crm.** Rejected: Crm would become the owner of everything around sales and purchasing, and Reference's fabrics and Purchasing would depend on the sales module.
3. **A new module `Counterparties` with its own schema (chosen).** It owns who Brevi deals with: clients and suppliers, their contacts and their KeepinCRM links.

## Decision

- Module `Counterparties` with the five layers, schema `counterparties`, its own `DbContext`, migration history and outbox. It references only `ActivityLog.Contracts`.
- `Counterparties.Contracts` offers `ICustomerDirectory`, `ISupplierDirectory`, `ISupplierRegistry` (name resolution for sheet imports) and declares two ports that downstream modules implement: `ICustomerUsageSource` (Crm: clients a КП uses) and `ISupplierUsageSource` (Reference: fabrics and accessories; Catalog: PPE products, supplier offers and price sources; Warehouse: fabric movements; Purchasing: purchase messages; the delete asks them all).
- `CustomerId` and `SupplierId` stay in the shared kernel with their namespaces; only the owner changes.
- One KeepinCRM integration folder (`Integrations/KeepinCrm/{Clients,Suppliers}`) and one `KeepinCrm` option section.
- No foreign key crosses schemas: the fabric and accessory supplier columns keep their indexes, and the delete of a supplier in use is refused by the usage port instead of the old cascade.
- The API moves to `/api/counterparties/customers` and `/api/counterparties/suppliers`; the page «Контрагенти» moves to the access group «Менеджер сервісу» with the same key.
- The move is expand and contract: release 1 copies the data with the same ids and keeps the old tables and paths (hidden aliases); release 2 (2026-12-16) removed them ([CP-001](../../specs/counterparties/001-counterparties-module/README.md)).

## Consequences

- Crm, Reference, Accounting, Production, Purchasing, Warehouse, Catalog, Deals (its KeepinCRM import links a deal to its client, [ADR-0022](0022-deals-module.md)) and the jobs `CatalogImport` and `SewingPricing` read clients and suppliers through `Counterparties.Contracts` (the jobs through `CounterpartiesDbContext`). Accounting and Purchasing no longer depend on Crm or Reference.
- Crm keeps `QuoteCustomer` on КП, tasks and calculations and checks a client through its own port `ICrmCustomerReader`.
- «Журнал дій» lists client and supplier changes with source module Counterparties.
- Responses, inputs, validation messages and error codes do not change, so brevi-web only changes paths and the menu group.
- Since release 2 `counterparties` holds the only copy of clients and suppliers: the old `crm` client tables and `reference."Suppliers"` are dropped, and going back past release 2 means restoring a backup ([rollback runbook](../../specs/counterparties/001-counterparties-module/README.md#rollback-runbook)).
