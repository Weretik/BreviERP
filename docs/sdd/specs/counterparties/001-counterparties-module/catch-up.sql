-- CP-001 release 1 catch-up: copies the client and supplier rows that the previous API wrote to the old tables
-- after the InitialCounterparties copy and before traffic moved to the new API.
-- History only: release 2 (2026-12-16) dropped the old tables, so it no longer runs on production.
--
-- Paste into psql on the production database right after the deploy (runbook step 3). Idempotent: every insert
-- skips rows that are already there (ON CONFLICT DO NOTHING), so running it twice adds nothing the second time.
--
-- Which rows: the copy started every counterparties identity 1000 ids past the old crm sequence (IdentityGap), so
-- ids the previous API handed out after the copy lie in [start - 1000, start) of the counterparties sequence and can
-- never be ids of rows the new API created. A child row is copied only when its parent is already in counterparties,
-- so it always attaches to the same parent as in the old table. Rows the previous API changed or deleted after the
-- copy are not handled here: row-count-check.sql lists them for a manual fix.
BEGIN;

CREATE TEMPORARY TABLE cp001_late_range ON COMMIT DROP AS
SELECT t AS "Table", s.seqstart - 1000 AS "From", s.seqstart AS "Before"
FROM unnest(ARRAY['Customers', 'CustomerContacts', 'ContactChannels', 'CustomerExternalIdentities', 'MutationRequests']) AS t
JOIN pg_sequence s ON s.seqrelid = pg_get_serial_sequence(format('counterparties.%I', t), 'Id')::regclass;

INSERT INTO counterparties."Customers" ("Id", "PublicId", "Kind", "DisplayName", "NormalizedName", "LegalName", "TaxIdentity", "OwnerId", "Active", "Revision", "CreatedAt", "UpdatedAt", "MergedIntoId", "KeepinSyncedAt")
SELECT o."Id", o."PublicId", o."Kind", o."DisplayName", o."NormalizedName", o."LegalName", o."TaxIdentity", o."OwnerId", o."Active", o."Revision", o."CreatedAt", o."UpdatedAt", o."MergedIntoId", o."KeepinSyncedAt"
FROM crm."Customers" o, cp001_late_range r
WHERE r."Table" = 'Customers' AND o."Id" >= r."From" AND o."Id" < r."Before"
  AND (o."MergedIntoId" IS NULL OR (o."MergedIntoId" >= r."From" AND o."MergedIntoId" < r."Before")
       OR EXISTS (SELECT 1 FROM counterparties."Customers" p WHERE p."Id" = o."MergedIntoId"))
ORDER BY o."Id"
ON CONFLICT DO NOTHING;

INSERT INTO counterparties."CustomerContacts" ("Id", "PublicId", "CustomerId", "Name", "Position", "Active", "IsPrimary")
SELECT o."Id", o."PublicId", o."CustomerId", o."Name", o."Position", o."Active", o."IsPrimary"
FROM crm."CustomerContacts" o, cp001_late_range r
WHERE r."Table" = 'CustomerContacts' AND o."Id" >= r."From" AND o."Id" < r."Before"
  AND EXISTS (SELECT 1 FROM counterparties."Customers" p WHERE p."Id" = o."CustomerId")
ORDER BY o."Id"
ON CONFLICT DO NOTHING;

INSERT INTO counterparties."ContactChannels" ("Id", "ContactId", "Kind", "Value", "NormalizedValue")
SELECT o."Id", o."ContactId", o."Kind", o."Value", o."NormalizedValue"
FROM crm."ContactChannels" o, cp001_late_range r
WHERE r."Table" = 'ContactChannels' AND o."Id" >= r."From" AND o."Id" < r."Before"
  AND EXISTS (SELECT 1 FROM counterparties."CustomerContacts" p WHERE p."Id" = o."ContactId")
ORDER BY o."Id"
ON CONFLICT DO NOTHING;

INSERT INTO counterparties."CustomerExternalIdentities" ("Id", "CustomerId", "Source", "Type", "ExternalId")
SELECT o."Id", o."CustomerId", o."Source", o."Type", o."ExternalId"
FROM crm."CustomerExternalIdentities" o, cp001_late_range r
WHERE r."Table" = 'CustomerExternalIdentities' AND o."Id" >= r."From" AND o."Id" < r."Before"
  AND EXISTS (SELECT 1 FROM counterparties."Customers" p WHERE p."Id" = o."CustomerId")
ORDER BY o."Id"
ON CONFLICT DO NOTHING;

INSERT INTO counterparties."MutationRequests" ("Id", "ActorId", "Operation", "RequestId", "PayloadHash", "CustomerPublicId", "IntentJson", "ResponseJson", "CreatedAt")
SELECT o."Id", o."ActorId", o."Operation", o."RequestId", o."PayloadHash", o."CustomerPublicId", o."IntentJson", o."ResponseJson", o."CreatedAt"
FROM crm."MutationRequests" o, cp001_late_range r
WHERE r."Table" = 'MutationRequests' AND o."Id" >= r."From" AND o."Id" < r."Before"
ORDER BY o."Id"
ON CONFLICT DO NOTHING;

-- Suppliers have no sequence (the admin gives the id), so a late supplier is copied only when neither its id nor its
-- name is taken in counterparties; one that clashes is listed by row-count-check.sql for a manual re-entry.
INSERT INTO counterparties."Suppliers" ("Id", "Name", "Link", "ContactPerson", "PhoneNumber", "Email", "PurchaseCategories", "Tags", "IsActive", "Notes", "KeepinCrmId", "KeepinSyncedAt")
SELECT o."Id", o."Name", o."Link", o."ContactPerson", o."PhoneNumber", o."Email", o."PurchaseCategories", o."Tags", o."IsActive", o."Notes", o."KeepinCrmId", o."KeepinSyncedAt"
FROM reference."Suppliers" o
WHERE NOT EXISTS (SELECT 1 FROM counterparties."Suppliers" n WHERE n."Id" = o."Id" OR n."Name" = o."Name")
ORDER BY o."Id"
ON CONFLICT DO NOTHING;

COMMIT;
