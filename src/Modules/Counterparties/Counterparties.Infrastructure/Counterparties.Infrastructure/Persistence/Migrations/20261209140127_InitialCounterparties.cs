using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Counterparties.Infrastructure.Persistence.Migrations
{
    /// <summary>
    /// CP-001 release 1 (expand): the counterparties schema, then a copy of every client row of crm and every supplier of
    /// reference with the same ids, public ids, revisions and timestamps (<see cref="CopySql"/>). Release 2 drops the old
    /// tables, so on a database without them the copy does nothing.
    /// </summary>
    public partial class InitialCounterparties : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "counterparties");

            migrationBuilder.AlterDatabase()
                .Annotation("Npgsql:PostgresExtension:pg_trgm", ",,");

            migrationBuilder.CreateTable(
                name: "Customers",
                schema: "counterparties",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    PublicId = table.Column<Guid>(type: "uuid", nullable: false),
                    Kind = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    DisplayName = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    NormalizedName = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    LegalName = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    TaxIdentity = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: true),
                    OwnerId = table.Column<int>(type: "integer", nullable: false),
                    Active = table.Column<bool>(type: "boolean", nullable: false),
                    Revision = table.Column<long>(type: "bigint", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    MergedIntoId = table.Column<long>(type: "bigint", nullable: true),
                    KeepinSyncedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    SearchText = table.Column<string>(type: "text", nullable: true, computedColumnSql: "replace(replace(lower(coalesce(\"NormalizedName\", '') || ' ' || coalesce(\"TaxIdentity\", '')), '’', ''''), 'ʼ', '''')", stored: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Customers", x => x.Id);
                    table.CheckConstraint("CK_Customers_Kind", "\"Kind\" IN ('organization','person')");
                    table.CheckConstraint("CK_Customers_Revision", "\"Revision\" > 0");
                    table.ForeignKey(
                        name: "FK_Customers_Customers_MergedIntoId",
                        column: x => x.MergedIntoId,
                        principalSchema: "counterparties",
                        principalTable: "Customers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "MutationRequests",
                schema: "counterparties",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ActorId = table.Column<int>(type: "integer", nullable: false),
                    Operation = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    RequestId = table.Column<Guid>(type: "uuid", nullable: false),
                    PayloadHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    CustomerPublicId = table.Column<Guid>(type: "uuid", nullable: false),
                    IntentJson = table.Column<string>(type: "jsonb", nullable: false),
                    ResponseJson = table.Column<string>(type: "jsonb", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MutationRequests", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "OutboxMessages",
                schema: "counterparties",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Type = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Payload = table.Column<string>(type: "jsonb", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Attempts = table.Column<int>(type: "integer", nullable: false),
                    NextAttemptAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ProcessedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    LastError = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OutboxMessages", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Suppliers",
                schema: "counterparties",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Link = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: true),
                    ContactPerson = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    PhoneNumber = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    Email = table.Column<string>(type: "character varying(254)", maxLength: 254, nullable: true),
                    PurchaseCategories = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    Tags = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    Notes = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    KeepinCrmId = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                    KeepinSyncedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Suppliers", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "CustomerContacts",
                schema: "counterparties",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    PublicId = table.Column<Guid>(type: "uuid", nullable: false),
                    CustomerId = table.Column<long>(type: "bigint", nullable: false),
                    Name = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    Position = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    Active = table.Column<bool>(type: "boolean", nullable: false),
                    IsPrimary = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CustomerContacts", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CustomerContacts_Customers_CustomerId",
                        column: x => x.CustomerId,
                        principalSchema: "counterparties",
                        principalTable: "Customers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CustomerExternalIdentities",
                schema: "counterparties",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    CustomerId = table.Column<long>(type: "bigint", nullable: false),
                    Source = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    Type = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    ExternalId = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CustomerExternalIdentities", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CustomerExternalIdentities_Customers_CustomerId",
                        column: x => x.CustomerId,
                        principalSchema: "counterparties",
                        principalTable: "Customers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ContactChannels",
                schema: "counterparties",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ContactId = table.Column<long>(type: "bigint", nullable: false),
                    Kind = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    Value = table.Column<string>(type: "character varying(254)", maxLength: 254, nullable: false),
                    NormalizedValue = table.Column<string>(type: "character varying(254)", maxLength: 254, nullable: false),
                    SearchText = table.Column<string>(type: "text", nullable: true, computedColumnSql: "replace(replace(lower(coalesce(\"NormalizedValue\", '')), '’', ''''), 'ʼ', '''')", stored: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ContactChannels", x => x.Id);
                    table.CheckConstraint("CK_ContactChannels_Kind", "\"Kind\" IN ('email','phone')");
                    table.ForeignKey(
                        name: "FK_ContactChannels_CustomerContacts_ContactId",
                        column: x => x.ContactId,
                        principalSchema: "counterparties",
                        principalTable: "CustomerContacts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ContactChannels_ContactId_Kind_NormalizedValue",
                schema: "counterparties",
                table: "ContactChannels",
                columns: new[] { "ContactId", "Kind", "NormalizedValue" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ContactChannels_NormalizedValue",
                schema: "counterparties",
                table: "ContactChannels",
                column: "NormalizedValue");

            migrationBuilder.CreateIndex(
                name: "IX_ContactChannels_SearchText",
                schema: "counterparties",
                table: "ContactChannels",
                column: "SearchText")
                .Annotation("Npgsql:IndexMethod", "gin")
                .Annotation("Npgsql:IndexOperators", new[] { "gin_trgm_ops" });

            migrationBuilder.CreateIndex(
                name: "IX_CustomerContacts_PublicId",
                schema: "counterparties",
                table: "CustomerContacts",
                column: "PublicId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_CustomerContacts_ActivePrimary",
                schema: "counterparties",
                table: "CustomerContacts",
                column: "CustomerId",
                unique: true,
                filter: "\"IsPrimary\" AND \"Active\"");

            migrationBuilder.CreateIndex(
                name: "IX_CustomerExternalIdentities_CustomerId",
                schema: "counterparties",
                table: "CustomerExternalIdentities",
                column: "CustomerId");

            migrationBuilder.CreateIndex(
                name: "IX_CustomerExternalIdentities_Source_Type_ExternalId",
                schema: "counterparties",
                table: "CustomerExternalIdentities",
                columns: new[] { "Source", "Type", "ExternalId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Customers_MergedIntoId",
                schema: "counterparties",
                table: "Customers",
                column: "MergedIntoId");

            migrationBuilder.CreateIndex(
                name: "IX_Customers_NormalizedName",
                schema: "counterparties",
                table: "Customers",
                column: "NormalizedName");

            migrationBuilder.CreateIndex(
                name: "IX_Customers_OwnerId_Active_UpdatedAt",
                schema: "counterparties",
                table: "Customers",
                columns: new[] { "OwnerId", "Active", "UpdatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_Customers_PublicId",
                schema: "counterparties",
                table: "Customers",
                column: "PublicId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Customers_SearchText",
                schema: "counterparties",
                table: "Customers",
                column: "SearchText")
                .Annotation("Npgsql:IndexMethod", "gin")
                .Annotation("Npgsql:IndexOperators", new[] { "gin_trgm_ops" });

            migrationBuilder.CreateIndex(
                name: "IX_Customers_TaxIdentity",
                schema: "counterparties",
                table: "Customers",
                column: "TaxIdentity");

            migrationBuilder.CreateIndex(
                name: "IX_MutationRequests_ActorId_Operation_RequestId",
                schema: "counterparties",
                table: "MutationRequests",
                columns: new[] { "ActorId", "Operation", "RequestId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MutationRequests_CustomerPublicId",
                schema: "counterparties",
                table: "MutationRequests",
                column: "CustomerPublicId");

            migrationBuilder.CreateIndex(
                name: "IX_OutboxMessages_CreatedAt",
                schema: "counterparties",
                table: "OutboxMessages",
                column: "CreatedAt",
                filter: "\"ProcessedAt\" IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Suppliers_KeepinCrmId",
                schema: "counterparties",
                table: "Suppliers",
                column: "KeepinCrmId",
                unique: true,
                filter: "\"KeepinCrmId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Suppliers_Name",
                schema: "counterparties",
                table: "Suppliers",
                column: "Name",
                unique: true);

            migrationBuilder.Sql(CopySql);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ContactChannels",
                schema: "counterparties");

            migrationBuilder.DropTable(
                name: "CustomerExternalIdentities",
                schema: "counterparties");

            migrationBuilder.DropTable(
                name: "MutationRequests",
                schema: "counterparties");

            migrationBuilder.DropTable(
                name: "OutboxMessages",
                schema: "counterparties");

            migrationBuilder.DropTable(
                name: "Suppliers",
                schema: "counterparties");

            migrationBuilder.DropTable(
                name: "CustomerContacts",
                schema: "counterparties");

            migrationBuilder.DropTable(
                name: "Customers",
                schema: "counterparties");
        }
    }
}
