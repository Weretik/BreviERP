using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Crm.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddQuoteItemDecorations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_QuoteItems_Product",
                schema: "crm",
                table: "QuoteItems");

            migrationBuilder.AddColumn<string>(
                name: "DecorationKind",
                schema: "crm",
                table: "QuoteItems",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "DecorationQuantity",
                schema: "crm",
                table: "QuoteItems",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "DecorationUnitPrice",
                schema: "crm",
                table: "QuoteItems",
                type: "numeric(12,2)",
                precision: 12,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "IncludedEmbroideryPrice",
                schema: "crm",
                table: "QuoteItems",
                type: "numeric(12,2)",
                precision: 12,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "IncludedPrintPrice",
                schema: "crm",
                table: "QuoteItems",
                type: "numeric(12,2)",
                precision: 12,
                scale: 2,
                nullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_QuoteItems_Decoration",
                schema: "crm",
                table: "QuoteItems",
                sql: "(\"Kind\" = 'Decoration') = (\"DecorationKind\" IS NOT NULL) AND (\"DecorationKind\" IS NULL) = (\"DecorationQuantity\" IS NULL) AND (\"DecorationKind\" IS NULL) = (\"DecorationUnitPrice\" IS NULL) AND (\"DecorationQuantity\" IS NULL OR \"DecorationQuantity\" > 0) AND (\"DecorationUnitPrice\" IS NULL OR \"DecorationUnitPrice\" > 0)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_QuoteItems_Included",
                schema: "crm",
                table: "QuoteItems",
                sql: "(\"IncludedEmbroideryPrice\" IS NULL OR \"IncludedEmbroideryPrice\" >= 0) AND (\"IncludedPrintPrice\" IS NULL OR \"IncludedPrintPrice\" >= 0) AND (\"Kind\" NOT IN ('Embroidery', 'Decoration') OR (\"IncludedEmbroideryPrice\" IS NULL AND \"IncludedPrintPrice\" IS NULL))");

            migrationBuilder.AddCheckConstraint(
                name: "CK_QuoteItems_Product",
                schema: "crm",
                table: "QuoteItems",
                sql: "(\"Kind\" IN ('OneOffPpe', 'Embroidery', 'Decoration') AND \"ProductId\" IS NULL) OR \"Kind\" = 'CustomSewing' OR (\"Kind\" NOT IN ('OneOffPpe', 'CustomSewing', 'Embroidery', 'Decoration') AND \"ProductId\" IS NOT NULL)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_QuoteItems_Decoration",
                schema: "crm",
                table: "QuoteItems");

            migrationBuilder.DropCheckConstraint(
                name: "CK_QuoteItems_Included",
                schema: "crm",
                table: "QuoteItems");

            migrationBuilder.DropCheckConstraint(
                name: "CK_QuoteItems_Product",
                schema: "crm",
                table: "QuoteItems");

            migrationBuilder.DropColumn(
                name: "DecorationKind",
                schema: "crm",
                table: "QuoteItems");

            migrationBuilder.DropColumn(
                name: "DecorationQuantity",
                schema: "crm",
                table: "QuoteItems");

            migrationBuilder.DropColumn(
                name: "DecorationUnitPrice",
                schema: "crm",
                table: "QuoteItems");

            migrationBuilder.DropColumn(
                name: "IncludedEmbroideryPrice",
                schema: "crm",
                table: "QuoteItems");

            migrationBuilder.DropColumn(
                name: "IncludedPrintPrice",
                schema: "crm",
                table: "QuoteItems");

            migrationBuilder.AddCheckConstraint(
                name: "CK_QuoteItems_Product",
                schema: "crm",
                table: "QuoteItems",
                sql: "(\"Kind\" IN ('OneOffPpe', 'Embroidery') AND \"ProductId\" IS NULL) OR \"Kind\" = 'CustomSewing' OR (\"Kind\" NOT IN ('OneOffPpe', 'CustomSewing', 'Embroidery') AND \"ProductId\" IS NOT NULL)");
        }
    }
}
