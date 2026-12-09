namespace Counterparties.Infrastructure.Persistence.Migrations
{
    public partial class InitialCounterparties
    {
        /// <summary>
        /// Copies the clients (crm) and suppliers (reference) into counterparties with the same ids (CP-001 R-03). Each
        /// source is guarded by to_regclass, so a new database (no old tables) copies nothing; ON CONFLICT DO NOTHING makes
        /// a second run a no-op; the identity sequences then continue after the largest copied id. Suppliers have no
        /// sequence: their ids are set by the application (max + 1). The computed SearchText columns are not copied.
        /// </summary>
        internal const string CopySql = @"
DO $$
BEGIN
    IF to_regclass('crm.""Customers""') IS NOT NULL THEN
        INSERT INTO counterparties.""Customers"" (""Id"", ""PublicId"", ""Kind"", ""DisplayName"", ""NormalizedName"", ""LegalName"", ""TaxIdentity"", ""OwnerId"", ""Active"", ""Revision"", ""CreatedAt"", ""UpdatedAt"", ""MergedIntoId"", ""KeepinSyncedAt"")
        SELECT ""Id"", ""PublicId"", ""Kind"", ""DisplayName"", ""NormalizedName"", ""LegalName"", ""TaxIdentity"", ""OwnerId"", ""Active"", ""Revision"", ""CreatedAt"", ""UpdatedAt"", ""MergedIntoId"", ""KeepinSyncedAt"" FROM crm.""Customers"" ORDER BY ""Id""
        ON CONFLICT DO NOTHING;
        PERFORM setval(pg_get_serial_sequence('counterparties.""Customers""', 'Id'), COALESCE((SELECT MAX(""Id"") FROM counterparties.""Customers""), 0) + 1, false);
    END IF;
    IF to_regclass('crm.""CustomerContacts""') IS NOT NULL THEN
        INSERT INTO counterparties.""CustomerContacts"" (""Id"", ""PublicId"", ""CustomerId"", ""Name"", ""Position"", ""Active"", ""IsPrimary"")
        SELECT ""Id"", ""PublicId"", ""CustomerId"", ""Name"", ""Position"", ""Active"", ""IsPrimary"" FROM crm.""CustomerContacts"" ORDER BY ""Id""
        ON CONFLICT DO NOTHING;
        PERFORM setval(pg_get_serial_sequence('counterparties.""CustomerContacts""', 'Id'), COALESCE((SELECT MAX(""Id"") FROM counterparties.""CustomerContacts""), 0) + 1, false);
    END IF;
    IF to_regclass('crm.""ContactChannels""') IS NOT NULL THEN
        INSERT INTO counterparties.""ContactChannels"" (""Id"", ""ContactId"", ""Kind"", ""Value"", ""NormalizedValue"")
        SELECT ""Id"", ""ContactId"", ""Kind"", ""Value"", ""NormalizedValue"" FROM crm.""ContactChannels"" ORDER BY ""Id""
        ON CONFLICT DO NOTHING;
        PERFORM setval(pg_get_serial_sequence('counterparties.""ContactChannels""', 'Id'), COALESCE((SELECT MAX(""Id"") FROM counterparties.""ContactChannels""), 0) + 1, false);
    END IF;
    IF to_regclass('crm.""CustomerExternalIdentities""') IS NOT NULL THEN
        INSERT INTO counterparties.""CustomerExternalIdentities"" (""Id"", ""CustomerId"", ""Source"", ""Type"", ""ExternalId"")
        SELECT ""Id"", ""CustomerId"", ""Source"", ""Type"", ""ExternalId"" FROM crm.""CustomerExternalIdentities"" ORDER BY ""Id""
        ON CONFLICT DO NOTHING;
        PERFORM setval(pg_get_serial_sequence('counterparties.""CustomerExternalIdentities""', 'Id'), COALESCE((SELECT MAX(""Id"") FROM counterparties.""CustomerExternalIdentities""), 0) + 1, false);
    END IF;
    IF to_regclass('crm.""MutationRequests""') IS NOT NULL THEN
        INSERT INTO counterparties.""MutationRequests"" (""Id"", ""ActorId"", ""Operation"", ""RequestId"", ""PayloadHash"", ""CustomerPublicId"", ""IntentJson"", ""ResponseJson"", ""CreatedAt"")
        SELECT ""Id"", ""ActorId"", ""Operation"", ""RequestId"", ""PayloadHash"", ""CustomerPublicId"", ""IntentJson"", ""ResponseJson"", ""CreatedAt"" FROM crm.""MutationRequests"" ORDER BY ""Id""
        ON CONFLICT DO NOTHING;
        PERFORM setval(pg_get_serial_sequence('counterparties.""MutationRequests""', 'Id'), COALESCE((SELECT MAX(""Id"") FROM counterparties.""MutationRequests""), 0) + 1, false);
    END IF;
    IF to_regclass('reference.""Suppliers""') IS NOT NULL THEN
        INSERT INTO counterparties.""Suppliers"" (""Id"", ""Name"", ""Link"", ""ContactPerson"", ""PhoneNumber"", ""Email"", ""PurchaseCategories"", ""Tags"", ""IsActive"", ""Notes"", ""KeepinCrmId"", ""KeepinSyncedAt"")
        SELECT ""Id"", ""Name"", ""Link"", ""ContactPerson"", ""PhoneNumber"", ""Email"", ""PurchaseCategories"", ""Tags"", ""IsActive"", ""Notes"", ""KeepinCrmId"", ""KeepinSyncedAt"" FROM reference.""Suppliers"" ORDER BY ""Id""
        ON CONFLICT DO NOTHING;
    END IF;
END $$;";
    }
}
