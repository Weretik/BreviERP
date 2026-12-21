using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Counterparties.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddCustomerNames : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CustomerAliases",
                schema: "counterparties",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CustomerId = table.Column<long>(type: "bigint", nullable: false),
                    Name = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    SearchText = table.Column<string>(type: "text", nullable: true, computedColumnSql: "replace(replace(lower(coalesce(\"Name\", '')), '’', ''''), 'ʼ', '''')", stored: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CustomerAliases", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CustomerAliases_Customers_CustomerId",
                        column: x => x.CustomerId,
                        principalSchema: "counterparties",
                        principalTable: "Customers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CustomerLegalEntities",
                schema: "counterparties",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CustomerId = table.Column<long>(type: "bigint", nullable: false),
                    Name = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    TaxCode = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: true),
                    Iban = table.Column<string>(type: "character varying(34)", maxLength: 34, nullable: true),
                    Address = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    IsPrimary = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    SearchText = table.Column<string>(type: "text", nullable: true, computedColumnSql: "replace(replace(lower(coalesce(\"Name\", '') || ' ' || coalesce(\"TaxCode\", '')), '’', ''''), 'ʼ', '''')", stored: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CustomerLegalEntities", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CustomerLegalEntities_Customers_CustomerId",
                        column: x => x.CustomerId,
                        principalSchema: "counterparties",
                        principalTable: "Customers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CustomerAliases_CustomerId",
                schema: "counterparties",
                table: "CustomerAliases",
                column: "CustomerId");

            migrationBuilder.CreateIndex(
                name: "IX_CustomerAliases_SearchText",
                schema: "counterparties",
                table: "CustomerAliases",
                column: "SearchText")
                .Annotation("Npgsql:IndexMethod", "gin")
                .Annotation("Npgsql:IndexOperators", new[] { "gin_trgm_ops" });

            migrationBuilder.CreateIndex(
                name: "IX_CustomerLegalEntities_CustomerId",
                schema: "counterparties",
                table: "CustomerLegalEntities",
                column: "CustomerId");

            migrationBuilder.CreateIndex(
                name: "IX_CustomerLegalEntities_SearchText",
                schema: "counterparties",
                table: "CustomerLegalEntities",
                column: "SearchText")
                .Annotation("Npgsql:IndexMethod", "gin")
                .Annotation("Npgsql:IndexOperators", new[] { "gin_trgm_ops" });

            migrationBuilder.CreateIndex(
                name: "IX_CustomerLegalEntities_TaxCode",
                schema: "counterparties",
                table: "CustomerLegalEntities",
                column: "TaxCode");

            // CP-004: the requisites a card already has become its primary legal entity; the card's own columns stay, so
            // the previous release keeps working.
            migrationBuilder.Sql("""
                INSERT INTO counterparties."CustomerLegalEntities" ("Id", "CustomerId", "Name", "TaxCode", "IsPrimary", "CreatedAt")
                SELECT gen_random_uuid(), "Id", coalesce("LegalName", "DisplayName"), "TaxIdentity", true, "CreatedAt"
                FROM counterparties."Customers"
                WHERE "MergedIntoId" IS NULL AND ("LegalName" IS NOT NULL OR "TaxIdentity" IS NOT NULL);
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CustomerAliases",
                schema: "counterparties");

            migrationBuilder.DropTable(
                name: "CustomerLegalEntities",
                schema: "counterparties");
        }
    }
}
