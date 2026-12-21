using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Shipping.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddShipmentLegalEntity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "LegalEntityId",
                schema: "shipping",
                table: "Shipments",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "LegalEntityName",
                schema: "shipping",
                table: "Shipments",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "LegalEntityTaxCode",
                schema: "shipping",
                table: "Shipments",
                type: "character varying(80)",
                maxLength: 80,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "LegalEntityId",
                schema: "shipping",
                table: "Shipments");

            migrationBuilder.DropColumn(
                name: "LegalEntityName",
                schema: "shipping",
                table: "Shipments");

            migrationBuilder.DropColumn(
                name: "LegalEntityTaxCode",
                schema: "shipping",
                table: "Shipments");
        }
    }
}
