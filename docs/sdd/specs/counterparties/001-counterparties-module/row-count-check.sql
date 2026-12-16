-- CP-001 release 1 row-count check: run after the deploy, again after catch-up.sql. Read-only.
-- History only: release 2 (2026-12-16) dropped the old tables, so it no longer runs on production.

-- 1. Rows per table. Right after the deploy old = new; later new >= old (new rows go only to counterparties).
SELECT 'customers' AS t, (SELECT count(*) FROM crm."Customers") AS old, (SELECT count(*) FROM counterparties."Customers") AS new
UNION ALL SELECT 'contacts', (SELECT count(*) FROM crm."CustomerContacts"), (SELECT count(*) FROM counterparties."CustomerContacts")
UNION ALL SELECT 'channels', (SELECT count(*) FROM crm."ContactChannels"), (SELECT count(*) FROM counterparties."ContactChannels")
UNION ALL SELECT 'identities', (SELECT count(*) FROM crm."CustomerExternalIdentities"), (SELECT count(*) FROM counterparties."CustomerExternalIdentities")
UNION ALL SELECT 'mutations', (SELECT count(*) FROM crm."MutationRequests"), (SELECT count(*) FROM counterparties."MutationRequests")
UNION ALL SELECT 'suppliers', (SELECT count(*) FROM reference."Suppliers"), (SELECT count(*) FROM counterparties."Suppliers");

-- 2. Rows of the old tables that are missing in counterparties, per table: must be 0 after catch-up.sql.
SELECT 'customers' AS t, count(*) AS missing FROM crm."Customers" o WHERE NOT EXISTS (SELECT 1 FROM counterparties."Customers" n WHERE n."Id" = o."Id")
UNION ALL SELECT 'contacts', count(*) FROM crm."CustomerContacts" o WHERE NOT EXISTS (SELECT 1 FROM counterparties."CustomerContacts" n WHERE n."Id" = o."Id")
UNION ALL SELECT 'channels', count(*) FROM crm."ContactChannels" o WHERE NOT EXISTS (SELECT 1 FROM counterparties."ContactChannels" n WHERE n."Id" = o."Id")
UNION ALL SELECT 'identities', count(*) FROM crm."CustomerExternalIdentities" o WHERE NOT EXISTS (SELECT 1 FROM counterparties."CustomerExternalIdentities" n WHERE n."Id" = o."Id")
UNION ALL SELECT 'mutations', count(*) FROM crm."MutationRequests" o WHERE NOT EXISTS (SELECT 1 FROM counterparties."MutationRequests" n WHERE n."Id" = o."Id");

-- 3. Suppliers of reference that counterparties does not have with the same id and name: re-enter them by hand
--    (the previous API gave an id or a name that the new API used for another supplier). Must be empty.
SELECT o."Id", o."Name" FROM reference."Suppliers" o
WHERE NOT EXISTS (SELECT 1 FROM counterparties."Suppliers" n WHERE n."Id" = o."Id" AND n."Name" = o."Name");

-- 4. Old ids at or past the counterparties start: the previous API used up the whole gap. Must be empty; otherwise
--    stop and raise the counterparties identity past them before the new API reaches them.
SELECT t, max_old, seqstart FROM (
    SELECT 'Customers' AS t, (SELECT max("Id") FROM crm."Customers") AS max_old
    UNION ALL SELECT 'CustomerContacts', (SELECT max("Id") FROM crm."CustomerContacts")
    UNION ALL SELECT 'ContactChannels', (SELECT max("Id") FROM crm."ContactChannels")
    UNION ALL SELECT 'CustomerExternalIdentities', (SELECT max("Id") FROM crm."CustomerExternalIdentities")
    UNION ALL SELECT 'MutationRequests', (SELECT max("Id") FROM crm."MutationRequests")) o
JOIN pg_sequence s ON s.seqrelid = pg_get_serial_sequence(format('counterparties.%I', o.t), 'Id')::regclass
WHERE o.max_old >= s.seqstart;

-- 5. Clients the previous API changed after the copy: must be empty; otherwise copy those rows by hand.
SELECT o."Id" FROM crm."Customers" o JOIN counterparties."Customers" n USING ("Id")
WHERE o."Revision" <> n."Revision" AND o."UpdatedAt" > n."UpdatedAt";
