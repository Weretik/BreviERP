using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Crm.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddManagerTaskIsLeadCall : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsLeadCall",
                schema: "crm",
                table: "ManagerTasks",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            // Until now only a recorded lead call or the KeepinCRM import gave a task its lead.
            migrationBuilder.Sql(
                """UPDATE crm."ManagerTasks" SET "IsLeadCall" = TRUE WHERE "LeadId" IS NOT NULL AND "KeepinCrmTaskId" IS NULL;""");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsLeadCall",
                schema: "crm",
                table: "ManagerTasks");
        }
    }
}
