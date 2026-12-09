using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Crm.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddKeepinCrmTaskIdToManagerTasks : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "KeepinCrmSyncedVersion",
                schema: "crm",
                table: "ManagerTasks",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "KeepinCrmTaskId",
                schema: "crm",
                table: "ManagerTasks",
                type: "bigint",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_ManagerTasks_KeepinCrmTaskId",
                schema: "crm",
                table: "ManagerTasks",
                column: "KeepinCrmTaskId",
                unique: true,
                filter: "\"KeepinCrmTaskId\" IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_ManagerTasks_KeepinCrmTaskId",
                schema: "crm",
                table: "ManagerTasks");

            migrationBuilder.DropColumn(
                name: "KeepinCrmSyncedVersion",
                schema: "crm",
                table: "ManagerTasks");

            migrationBuilder.DropColumn(
                name: "KeepinCrmTaskId",
                schema: "crm",
                table: "ManagerTasks");
        }
    }
}
