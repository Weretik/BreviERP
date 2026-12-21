using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Counterparties.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddCustomerProfile : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ActivityType",
                schema: "counterparties",
                table: "Customers",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "EmployeeCount",
                schema: "counterparties",
                table: "Customers",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ProfileSourceFingerprint",
                schema: "counterparties",
                table: "Customers",
                type: "character varying(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "SearchText",
                schema: "counterparties",
                table: "Customers",
                type: "text",
                nullable: true,
                computedColumnSql: "replace(replace(lower(coalesce(\"NormalizedName\", '') || ' ' || coalesce(\"TaxIdentity\", '') || ' ' || coalesce(\"ActivityType\", '')), '’', ''''), 'ʼ', '''')",
                stored: true,
                oldClrType: typeof(string),
                oldType: "text",
                oldNullable: true,
                oldComputedColumnSql: "replace(replace(lower(coalesce(\"NormalizedName\", '') || ' ' || coalesce(\"TaxIdentity\", '')), '’', ''''), 'ʼ', '''')",
                oldStored: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ActivityType",
                schema: "counterparties",
                table: "Customers");

            migrationBuilder.DropColumn(
                name: "EmployeeCount",
                schema: "counterparties",
                table: "Customers");

            migrationBuilder.DropColumn(
                name: "ProfileSourceFingerprint",
                schema: "counterparties",
                table: "Customers");

            migrationBuilder.AlterColumn<string>(
                name: "SearchText",
                schema: "counterparties",
                table: "Customers",
                type: "text",
                nullable: true,
                computedColumnSql: "replace(replace(lower(coalesce(\"NormalizedName\", '') || ' ' || coalesce(\"TaxIdentity\", '')), '’', ''''), 'ʼ', '''')",
                stored: true,
                oldClrType: typeof(string),
                oldType: "text",
                oldNullable: true,
                oldComputedColumnSql: "replace(replace(lower(coalesce(\"NormalizedName\", '') || ' ' || coalesce(\"TaxIdentity\", '') || ' ' || coalesce(\"ActivityType\", '')), '’', ''''), 'ʼ', '''')",
                oldStored: true);
        }
    }
}
