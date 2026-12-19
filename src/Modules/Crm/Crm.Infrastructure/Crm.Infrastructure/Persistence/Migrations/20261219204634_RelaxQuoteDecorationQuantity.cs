using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Crm.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RelaxQuoteDecorationQuantity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_QuoteItems_Decoration",
                schema: "crm",
                table: "QuoteItems");

            migrationBuilder.AddCheckConstraint(
                name: "CK_QuoteItems_Decoration",
                schema: "crm",
                table: "QuoteItems",
                sql: "(\"Kind\" = 'Decoration') = (\"DecorationKind\" IS NOT NULL) AND (\"DecorationKind\" IS NOT NULL OR \"DecorationQuantity\" IS NULL) AND (\"DecorationKind\" IS NULL) = (\"DecorationUnitPrice\" IS NULL) AND (\"DecorationQuantity\" IS NULL OR \"DecorationQuantity\" > 0) AND (\"DecorationUnitPrice\" IS NULL OR \"DecorationUnitPrice\" > 0)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_QuoteItems_Decoration",
                schema: "crm",
                table: "QuoteItems");

            migrationBuilder.AddCheckConstraint(
                name: "CK_QuoteItems_Decoration",
                schema: "crm",
                table: "QuoteItems",
                sql: "(\"Kind\" = 'Decoration') = (\"DecorationKind\" IS NOT NULL) AND (\"DecorationKind\" IS NULL) = (\"DecorationQuantity\" IS NULL) AND (\"DecorationKind\" IS NULL) = (\"DecorationUnitPrice\" IS NULL) AND (\"DecorationQuantity\" IS NULL OR \"DecorationQuantity\" > 0) AND (\"DecorationUnitPrice\" IS NULL OR \"DecorationUnitPrice\" > 0)");
        }
    }
}
