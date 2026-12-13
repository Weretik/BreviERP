using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Counterparties.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddCustomerHistoryAndNotes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "SourceFingerprint",
                schema: "counterparties",
                table: "Customers",
                type: "character varying(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SourceFingerprint",
                schema: "counterparties",
                table: "CustomerContacts",
                type: "character varying(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SourceKey",
                schema: "counterparties",
                table: "CustomerContacts",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "CustomerChanges",
                schema: "counterparties",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    CustomerId = table.Column<long>(type: "bigint", nullable: false),
                    OccurredAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    AuthorUserId = table.Column<int>(type: "integer", nullable: true),
                    Action = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    Subject = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    Changes = table.Column<string>(type: "jsonb", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CustomerChanges", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CustomerChanges_Customers_CustomerId",
                        column: x => x.CustomerId,
                        principalSchema: "counterparties",
                        principalTable: "Customers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CustomerNotes",
                schema: "counterparties",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    PublicId = table.Column<Guid>(type: "uuid", nullable: false),
                    CustomerId = table.Column<long>(type: "bigint", nullable: false),
                    SourceKey = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    Text = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                    WrittenAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    AuthorName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CustomerNotes", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CustomerNotes_Customers_CustomerId",
                        column: x => x.CustomerId,
                        principalSchema: "counterparties",
                        principalTable: "Customers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            // CP-002 R-02: the old «KeepinCRM» contact becomes the client's main KeepinCRM contact, keyed by its lowest
            // KeepinCRM id; the position was only a marker. Its channels are split on the next sync.
            migrationBuilder.Sql("""
                UPDATE counterparties."CustomerContacts" AS c
                SET "SourceKey" = 'keepincrm:' || k."ExternalId" || ':client', "Position" = NULL
                FROM (
                    SELECT DISTINCT ON ("CustomerId") "CustomerId", "ExternalId"
                    FROM counterparties."CustomerExternalIdentities"
                    WHERE "Source" = 'keepincrm' AND "Type" = 'client'
                    ORDER BY "CustomerId", CASE WHEN "ExternalId" ~ '^[0-9]{1,18}$' THEN "ExternalId"::bigint END NULLS LAST, "ExternalId"
                ) AS k
                WHERE c."CustomerId" = k."CustomerId" AND c."Position" = 'KeepinCRM'
                  AND c."Id" = (SELECT MIN(o."Id") FROM counterparties."CustomerContacts" AS o
                                WHERE o."CustomerId" = c."CustomerId" AND o."Position" = 'KeepinCRM');
                """);

            migrationBuilder.CreateIndex(
                name: "IX_CustomerContacts_CustomerId_SourceKey",
                schema: "counterparties",
                table: "CustomerContacts",
                columns: new[] { "CustomerId", "SourceKey" },
                unique: true,
                filter: "\"SourceKey\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_CustomerChanges_CustomerId_OccurredAt_Id",
                schema: "counterparties",
                table: "CustomerChanges",
                columns: new[] { "CustomerId", "OccurredAt", "Id" },
                descending: new[] { false, true, true });

            migrationBuilder.CreateIndex(
                name: "IX_CustomerNotes_CustomerId_SourceKey",
                schema: "counterparties",
                table: "CustomerNotes",
                columns: new[] { "CustomerId", "SourceKey" },
                unique: true,
                filter: "\"SourceKey\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_CustomerNotes_PublicId",
                schema: "counterparties",
                table: "CustomerNotes",
                column: "PublicId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CustomerChanges",
                schema: "counterparties");

            migrationBuilder.DropTable(
                name: "CustomerNotes",
                schema: "counterparties");

            migrationBuilder.DropIndex(
                name: "IX_CustomerContacts_CustomerId_SourceKey",
                schema: "counterparties",
                table: "CustomerContacts");

            migrationBuilder.DropColumn(
                name: "SourceFingerprint",
                schema: "counterparties",
                table: "Customers");

            migrationBuilder.DropColumn(
                name: "SourceFingerprint",
                schema: "counterparties",
                table: "CustomerContacts");

            migrationBuilder.DropColumn(
                name: "SourceKey",
                schema: "counterparties",
                table: "CustomerContacts");
        }
    }
}
