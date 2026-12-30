using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Deals.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddDealPrepayment : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateOnly>(
                name: "PrepaidOn",
                schema: "deals",
                table: "Deals",
                type: "date",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Deals_OpenedAt_Prepaid",
                schema: "deals",
                table: "Deals",
                column: "OpenedAt",
                filter: "\"PrepaidOn\" IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Deals_OpenedAt_Prepaid",
                schema: "deals",
                table: "Deals");

            migrationBuilder.DropColumn(
                name: "PrepaidOn",
                schema: "deals",
                table: "Deals");
        }
    }
}
