using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Crm.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddQuoteOptionFullCost : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "FullCost",
                schema: "crm",
                table: "QuoteItemOptions",
                type: "numeric(12,2)",
                precision: 12,
                scale: 2,
                nullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_QuoteItemOptions_FullCost",
                schema: "crm",
                table: "QuoteItemOptions",
                sql: "\"FullCost\" IS NULL OR \"FullCost\" >= 0");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_QuoteItemOptions_FullCost",
                schema: "crm",
                table: "QuoteItemOptions");

            migrationBuilder.DropColumn(
                name: "FullCost",
                schema: "crm",
                table: "QuoteItemOptions");
        }
    }
}
