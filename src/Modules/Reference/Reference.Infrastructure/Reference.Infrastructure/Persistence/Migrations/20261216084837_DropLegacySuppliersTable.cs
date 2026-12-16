using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Reference.Infrastructure.Persistence.Migrations
{
    /// <summary>
    /// CP-001 release 2 (contract): drops reference."Suppliers", which release 1 copied into counterparties."Suppliers"
    /// and kept for a rollback. Nothing maps or reads it, and release 1 already dropped the fabric and accessory foreign
    /// keys to it (their id columns and indexes stay). Supplier ids are given by the application, so there is no
    /// sequence. A database that still has suppliers here but no counterparties."Suppliers" (release 1 not applied) stops
    /// the deploy instead of losing them. Down recreates only the empty table, so earlier Down steps still work on a test
    /// database; the rows come back only from a backup.
    /// </summary>
    public partial class DropLegacySuppliersTable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DO $$
                BEGIN
                    IF to_regclass('reference."Suppliers"') IS NOT NULL AND to_regclass('counterparties."Suppliers"') IS NULL THEN
                        IF EXISTS (SELECT 1 FROM reference."Suppliers") THEN
                            RAISE EXCEPTION 'CP-001 release 2: reference."Suppliers" has rows but counterparties."Suppliers" does not exist; deploy release 1 first';
                        END IF;
                    END IF;
                END $$;
                """);
            migrationBuilder.Sql("""DROP TABLE IF EXISTS reference."Suppliers";""");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                CREATE TABLE IF NOT EXISTS reference."Suppliers" (
                    "Id" integer NOT NULL CONSTRAINT "PK_Suppliers" PRIMARY KEY,
                    "Name" character varying(200) NOT NULL,
                    "Link" character varying(2048),
                    "ContactPerson" character varying(200),
                    "PhoneNumber" character varying(100),
                    "Notes" character varying(500),
                    "Email" character varying(254),
                    "IsActive" boolean NOT NULL DEFAULT true,
                    "KeepinCrmId" character varying(32),
                    "KeepinSyncedAt" timestamp with time zone,
                    "PurchaseCategories" character varying(200),
                    "Tags" character varying(500));
                CREATE UNIQUE INDEX IF NOT EXISTS "IX_Suppliers_KeepinCrmId" ON reference."Suppliers" ("KeepinCrmId") WHERE "KeepinCrmId" IS NOT NULL;
                CREATE UNIQUE INDEX IF NOT EXISTS "IX_Suppliers_Name" ON reference."Suppliers" ("Name");
                """);
        }
    }
}
