using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Deals.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddDealLegalEntity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "LegalEntityId",
                schema: "deals",
                table: "Deals",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "LegalEntityName",
                schema: "deals",
                table: "Deals",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "LegalEntityTaxCode",
                schema: "deals",
                table: "Deals",
                type: "character varying(80)",
                maxLength: 80,
                nullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "SearchText",
                schema: "deals",
                table: "Deals",
                type: "text",
                nullable: true,
                computedColumnSql: "replace(replace(lower(coalesce(\"Title\", '') || ' ' || coalesce(\"CustomerName\", '') || ' ' || coalesce(\"LegalEntityName\", '') || ' ' || coalesce(\"LegalEntityTaxCode\", '')), '’', ''''), 'ʼ', '''')",
                stored: true,
                oldClrType: typeof(string),
                oldType: "text",
                oldNullable: true,
                oldComputedColumnSql: "replace(replace(lower(coalesce(\"Title\", '') || ' ' || coalesce(\"CustomerName\", '')), '’', ''''), 'ʼ', '''')",
                oldStored: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // The computed column reads the entity columns, so it goes back first.
            migrationBuilder.AlterColumn<string>(
                name: "SearchText",
                schema: "deals",
                table: "Deals",
                type: "text",
                nullable: true,
                computedColumnSql: "replace(replace(lower(coalesce(\"Title\", '') || ' ' || coalesce(\"CustomerName\", '')), '’', ''''), 'ʼ', '''')",
                stored: true,
                oldClrType: typeof(string),
                oldType: "text",
                oldNullable: true,
                oldComputedColumnSql: "replace(replace(lower(coalesce(\"Title\", '') || ' ' || coalesce(\"CustomerName\", '') || ' ' || coalesce(\"LegalEntityName\", '') || ' ' || coalesce(\"LegalEntityTaxCode\", '')), '’', ''''), 'ʼ', '''')",
                oldStored: true);

            migrationBuilder.DropColumn(
                name: "LegalEntityId",
                schema: "deals",
                table: "Deals");

            migrationBuilder.DropColumn(
                name: "LegalEntityName",
                schema: "deals",
                table: "Deals");

            migrationBuilder.DropColumn(
                name: "LegalEntityTaxCode",
                schema: "deals",
                table: "Deals");
        }
    }
}
