using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Crm.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ConvertLeadsToCustomers : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ConversionRequestHash",
                schema: "crm",
                table: "Leads",
                type: "character varying(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ConversionRequestId",
                schema: "crm",
                table: "Leads",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "ConvertedAt",
                schema: "crm",
                table: "Leads",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ConvertedByName",
                schema: "crm",
                table: "Leads",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ConvertedByUserId",
                schema: "crm",
                table: "Leads",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "ConvertedCustomerId",
                schema: "crm",
                table: "Leads",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ConvertedCustomerName",
                schema: "crm",
                table: "Leads",
                type: "character varying(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ConvertedCustomerPublicId",
                schema: "crm",
                table: "Leads",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Leads_ConversionRequestId",
                schema: "crm",
                table: "Leads",
                column: "ConversionRequestId",
                unique: true,
                filter: "\"ConversionRequestId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Leads_ConvertedCustomerPublicId",
                schema: "crm",
                table: "Leads",
                column: "ConvertedCustomerPublicId",
                filter: "\"ConvertedCustomerPublicId\" IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Leads_Conversion",
                schema: "crm",
                table: "Leads",
                sql: "num_nonnulls(\"ConvertedCustomerId\", \"ConvertedCustomerPublicId\", \"ConvertedCustomerName\", \"ConvertedAt\", \"ConvertedByUserId\", \"ConvertedByName\", \"ConversionRequestId\", \"ConversionRequestHash\") IN (0, 8)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Leads_ConversionRequestId",
                schema: "crm",
                table: "Leads");

            migrationBuilder.DropIndex(
                name: "IX_Leads_ConvertedCustomerPublicId",
                schema: "crm",
                table: "Leads");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Leads_Conversion",
                schema: "crm",
                table: "Leads");

            migrationBuilder.DropColumn(
                name: "ConversionRequestHash",
                schema: "crm",
                table: "Leads");

            migrationBuilder.DropColumn(
                name: "ConversionRequestId",
                schema: "crm",
                table: "Leads");

            migrationBuilder.DropColumn(
                name: "ConvertedAt",
                schema: "crm",
                table: "Leads");

            migrationBuilder.DropColumn(
                name: "ConvertedByName",
                schema: "crm",
                table: "Leads");

            migrationBuilder.DropColumn(
                name: "ConvertedByUserId",
                schema: "crm",
                table: "Leads");

            migrationBuilder.DropColumn(
                name: "ConvertedCustomerId",
                schema: "crm",
                table: "Leads");

            migrationBuilder.DropColumn(
                name: "ConvertedCustomerName",
                schema: "crm",
                table: "Leads");

            migrationBuilder.DropColumn(
                name: "ConvertedCustomerPublicId",
                schema: "crm",
                table: "Leads");
        }
    }
}
