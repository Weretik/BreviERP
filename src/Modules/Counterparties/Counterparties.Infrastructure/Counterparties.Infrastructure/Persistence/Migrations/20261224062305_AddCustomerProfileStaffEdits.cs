using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Counterparties.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddCustomerProfileStaffEdits : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "ActivityTypeKeptByStaff",
                schema: "counterparties",
                table: "Customers",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "EmployeeCountKeptByStaff",
                schema: "counterparties",
                table: "Customers",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            // A field is staff's when the history shows a staff change of it, or when it holds a value that the sync
            // never wrote (typed when the card was created). ProfileSourceFingerprint is no longer read; it stays for
            // the previous release and is dropped later.
            migrationBuilder.Sql(KeepStaffField("ActivityType", "ActivityTypeKeptByStaff", "Вид діяльності"));
            migrationBuilder.Sql(KeepStaffField("EmployeeCount", "EmployeeCountKeptByStaff", "Кількість працівників"));
        }

        private static string KeepStaffField(string column, string flag, string label) => $$"""
            UPDATE counterparties."Customers" AS c SET "{{flag}}" = TRUE
            WHERE EXISTS (SELECT 1 FROM counterparties."CustomerChanges" AS h
                    WHERE h."CustomerId" = c."Id" AND h."AuthorUserId" IS NOT NULL
                    AND h."Changes" @> '[{"field": "{{label}}"}]')
                OR (c."{{column}}" IS NOT NULL AND NOT EXISTS (SELECT 1 FROM counterparties."CustomerChanges" AS h
                    WHERE h."CustomerId" = c."Id" AND h."AuthorUserId" IS NULL
                    AND h."Changes" @> '[{"field": "{{label}}"}]'));
            """;

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ActivityTypeKeptByStaff",
                schema: "counterparties",
                table: "Customers");

            migrationBuilder.DropColumn(
                name: "EmployeeCountKeptByStaff",
                schema: "counterparties",
                table: "Customers");
        }
    }
}
