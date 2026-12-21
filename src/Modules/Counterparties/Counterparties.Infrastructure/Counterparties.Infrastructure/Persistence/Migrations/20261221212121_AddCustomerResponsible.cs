using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Counterparties.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddCustomerResponsible : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ResponsibleName",
                schema: "counterparties",
                table: "Customers",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ResponsibleSourceFingerprint",
                schema: "counterparties",
                table: "Customers",
                type: "character varying(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ResponsibleUserId",
                schema: "counterparties",
                table: "Customers",
                type: "integer",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ResponsibleName",
                schema: "counterparties",
                table: "Customers");

            migrationBuilder.DropColumn(
                name: "ResponsibleSourceFingerprint",
                schema: "counterparties",
                table: "Customers");

            migrationBuilder.DropColumn(
                name: "ResponsibleUserId",
                schema: "counterparties",
                table: "Customers");
        }
    }
}
