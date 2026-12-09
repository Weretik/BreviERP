namespace Counterparties.Infrastructure.Persistence.Migrations
{
    public partial class InitialCounterparties
    {
        /// <summary>
        /// How far past the old crm sequence the counterparties identities start (CP-001 R-03). The previous API keeps
        /// handing out crm ids until traffic moves; those ids fall into this gap, so they never meet an id of the new
        /// module, and the catch-up script finds them there (start - gap ≤ id &lt; start).
        /// </summary>
        internal const int IdentityGap = 1000;

        /// <summary>
        /// Copies the clients (crm) and suppliers (reference) into counterparties with the same ids (CP-001 R-03). Each
        /// source is guarded by to_regclass, so a new database (no old tables) copies nothing; ON CONFLICT DO NOTHING makes
        /// a second run a no-op. Each identity then starts (START and RESTART) at GREATEST(largest copied id, current
        /// value of the matching crm sequence) + <see cref="IdentityGap"/>, never lower than it already is, so a second
        /// run changes nothing. Suppliers have no sequence: their ids are set by the application (max + 1). The computed
        /// SearchText columns are not copied.
        /// </summary>
        internal const string CopySql = @"
DO $$
DECLARE
    t text;
    copied bigint;
    old_sequence text;
    old_last bigint;
    new_sequence regclass;
    new_start bigint;
    new_max bigint;
BEGIN
    IF to_regclass('crm.""Customers""') IS NOT NULL THEN
        INSERT INTO counterparties.""Customers"" (""Id"", ""PublicId"", ""Kind"", ""DisplayName"", ""NormalizedName"", ""LegalName"", ""TaxIdentity"", ""OwnerId"", ""Active"", ""Revision"", ""CreatedAt"", ""UpdatedAt"", ""MergedIntoId"", ""KeepinSyncedAt"")
        SELECT ""Id"", ""PublicId"", ""Kind"", ""DisplayName"", ""NormalizedName"", ""LegalName"", ""TaxIdentity"", ""OwnerId"", ""Active"", ""Revision"", ""CreatedAt"", ""UpdatedAt"", ""MergedIntoId"", ""KeepinSyncedAt"" FROM crm.""Customers"" ORDER BY ""Id""
        ON CONFLICT DO NOTHING;
    END IF;
    IF to_regclass('crm.""CustomerContacts""') IS NOT NULL THEN
        INSERT INTO counterparties.""CustomerContacts"" (""Id"", ""PublicId"", ""CustomerId"", ""Name"", ""Position"", ""Active"", ""IsPrimary"")
        SELECT ""Id"", ""PublicId"", ""CustomerId"", ""Name"", ""Position"", ""Active"", ""IsPrimary"" FROM crm.""CustomerContacts"" ORDER BY ""Id""
        ON CONFLICT DO NOTHING;
    END IF;
    IF to_regclass('crm.""ContactChannels""') IS NOT NULL THEN
        INSERT INTO counterparties.""ContactChannels"" (""Id"", ""ContactId"", ""Kind"", ""Value"", ""NormalizedValue"")
        SELECT ""Id"", ""ContactId"", ""Kind"", ""Value"", ""NormalizedValue"" FROM crm.""ContactChannels"" ORDER BY ""Id""
        ON CONFLICT DO NOTHING;
    END IF;
    IF to_regclass('crm.""CustomerExternalIdentities""') IS NOT NULL THEN
        INSERT INTO counterparties.""CustomerExternalIdentities"" (""Id"", ""CustomerId"", ""Source"", ""Type"", ""ExternalId"")
        SELECT ""Id"", ""CustomerId"", ""Source"", ""Type"", ""ExternalId"" FROM crm.""CustomerExternalIdentities"" ORDER BY ""Id""
        ON CONFLICT DO NOTHING;
    END IF;
    IF to_regclass('crm.""MutationRequests""') IS NOT NULL THEN
        INSERT INTO counterparties.""MutationRequests"" (""Id"", ""ActorId"", ""Operation"", ""RequestId"", ""PayloadHash"", ""CustomerPublicId"", ""IntentJson"", ""ResponseJson"", ""CreatedAt"")
        SELECT ""Id"", ""ActorId"", ""Operation"", ""RequestId"", ""PayloadHash"", ""CustomerPublicId"", ""IntentJson"", ""ResponseJson"", ""CreatedAt"" FROM crm.""MutationRequests"" ORDER BY ""Id""
        ON CONFLICT DO NOTHING;
    END IF;
    IF to_regclass('reference.""Suppliers""') IS NOT NULL THEN
        INSERT INTO counterparties.""Suppliers"" (""Id"", ""Name"", ""Link"", ""ContactPerson"", ""PhoneNumber"", ""Email"", ""PurchaseCategories"", ""Tags"", ""IsActive"", ""Notes"", ""KeepinCrmId"", ""KeepinSyncedAt"")
        SELECT ""Id"", ""Name"", ""Link"", ""ContactPerson"", ""PhoneNumber"", ""Email"", ""PurchaseCategories"", ""Tags"", ""IsActive"", ""Notes"", ""KeepinCrmId"", ""KeepinSyncedAt"" FROM reference.""Suppliers"" ORDER BY ""Id""
        ON CONFLICT DO NOTHING;
    END IF;
    FOREACH t IN ARRAY ARRAY['Customers', 'CustomerContacts', 'ContactChannels', 'CustomerExternalIdentities', 'MutationRequests'] LOOP
        CONTINUE WHEN to_regclass(format('crm.%I', t)) IS NULL;
        EXECUTE format('SELECT COALESCE(MAX(""Id""), 0) FROM crm.%I', t) INTO copied;
        old_last := 0;
        old_sequence := pg_get_serial_sequence(format('crm.%I', t), 'Id');
        IF old_sequence IS NOT NULL THEN
            EXECUTE format('SELECT CASE WHEN is_called THEN last_value ELSE 0 END FROM %s', old_sequence) INTO old_last;
        END IF;
        new_start := GREATEST(copied, old_last) + 1000; -- IdentityGap
        new_sequence := pg_get_serial_sequence(format('counterparties.%I', t), 'Id')::regclass;
        CONTINUE WHEN new_start <= (SELECT seqstart FROM pg_sequence WHERE seqrelid = new_sequence);
        EXECUTE format('SELECT COALESCE(MAX(""Id""), 0) FROM counterparties.%I', t) INTO new_max;
        EXECUTE format('ALTER TABLE counterparties.%I ALTER COLUMN ""Id"" SET START WITH %s RESTART WITH %s',
            t, new_start, GREATEST(new_start, new_max + 1));
    END LOOP;
END $$;";
    }
}
