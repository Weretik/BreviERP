using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ActivityLog.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddActivityViaAgent : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "ViaAgent",
                schema: "activity_log",
                table: "ActivityEntries",
                type: "boolean",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ViaAgent",
                schema: "activity_log",
                table: "ActivityEntries");
        }
    }
}
