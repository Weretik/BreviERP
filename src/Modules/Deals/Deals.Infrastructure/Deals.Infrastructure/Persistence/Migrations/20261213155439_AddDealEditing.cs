using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Deals.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddDealEditing : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "KeepinCrmSyncedVersion",
                schema: "deals",
                table: "Deals",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RequestHash",
                schema: "deals",
                table: "Deals",
                type: "character varying(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "RequestId",
                schema: "deals",
                table: "Deals",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Deals_RequestId",
                schema: "deals",
                table: "Deals",
                column: "RequestId",
                unique: true,
                filter: "\"RequestId\" IS NOT NULL");

            // DEAL-002 D4: imported deals are in sync with KeepinCRM until someone changes them in Brevi.
            migrationBuilder.Sql(
                "UPDATE deals.\"Deals\" SET \"KeepinCrmSyncedVersion\" = \"Version\" WHERE \"KeepinCrmAgreementId\" IS NOT NULL;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Deals_RequestId",
                schema: "deals",
                table: "Deals");

            migrationBuilder.DropColumn(
                name: "KeepinCrmSyncedVersion",
                schema: "deals",
                table: "Deals");

            migrationBuilder.DropColumn(
                name: "RequestHash",
                schema: "deals",
                table: "Deals");

            migrationBuilder.DropColumn(
                name: "RequestId",
                schema: "deals",
                table: "Deals");
        }
    }
}
