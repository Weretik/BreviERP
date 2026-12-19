using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Scheduling.Infrastructure.Persistence.Migrations
{
    /// <summary>
    /// «Дзвінки Binotel» (TEL-001 R-04) now starts on: switch on the row made while it was off and ask for a run at the
    /// next tick, so the history loads without a step in the admin. Down leaves the switch as it is.
    /// </summary>
    public partial class EnableBinotelCallsTask : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                UPDATE scheduling."ScheduledTasks"
                SET "Enabled" = TRUE,
                    "NextRunAt" = now(),
                    "RunRequestedAt" = COALESCE("RunRequestedAt", now()),
                    "RunRequestedBy" = COALESCE("RunRequestedBy", 'system'),
                    "UpdatedAt" = now(),
                    "UpdatedBy" = 'system',
                    "Version" = "Version" + 1
                WHERE "Key" = 'binotel-calls' AND "Enabled" = FALSE;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {

        }
    }
}
