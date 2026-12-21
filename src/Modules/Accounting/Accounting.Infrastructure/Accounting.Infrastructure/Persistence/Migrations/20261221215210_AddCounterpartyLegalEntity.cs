using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Accounting.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddCounterpartyLegalEntity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "LegalEntityId",
                schema: "accounting",
                table: "Transactions",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "LegalEntityName",
                schema: "accounting",
                table: "Transactions",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "LegalEntityTaxCode",
                schema: "accounting",
                table: "Transactions",
                type: "character varying(80)",
                maxLength: 80,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "AmbiguousClient",
                schema: "accounting",
                table: "BankStatementLines",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<Guid>(
                name: "LegalEntityId",
                schema: "accounting",
                table: "BankStatementLines",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "LegalEntityName",
                schema: "accounting",
                table: "BankStatementLines",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "LegalEntityTaxCode",
                schema: "accounting",
                table: "BankStatementLines",
                type: "character varying(80)",
                maxLength: 80,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "LegalEntityId",
                schema: "accounting",
                table: "Transactions");

            migrationBuilder.DropColumn(
                name: "LegalEntityName",
                schema: "accounting",
                table: "Transactions");

            migrationBuilder.DropColumn(
                name: "LegalEntityTaxCode",
                schema: "accounting",
                table: "Transactions");

            migrationBuilder.DropColumn(
                name: "AmbiguousClient",
                schema: "accounting",
                table: "BankStatementLines");

            migrationBuilder.DropColumn(
                name: "LegalEntityId",
                schema: "accounting",
                table: "BankStatementLines");

            migrationBuilder.DropColumn(
                name: "LegalEntityName",
                schema: "accounting",
                table: "BankStatementLines");

            migrationBuilder.DropColumn(
                name: "LegalEntityTaxCode",
                schema: "accounting",
                table: "BankStatementLines");
        }
    }
}
