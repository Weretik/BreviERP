using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Telephony.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialTelephony : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "telephony");

            migrationBuilder.CreateTable(
                name: "Calls",
                schema: "telephony",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BinotelCallId = table.Column<long>(type: "bigint", nullable: false),
                    StartedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Direction = table.Column<short>(type: "smallint", nullable: false),
                    Outcome = table.Column<short>(type: "smallint", nullable: false),
                    Disposition = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    ExternalNumber = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    ExternalKey = table.Column<string>(type: "character varying(9)", maxLength: 9, nullable: false),
                    InternalNumber = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    EmployeeName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    WaitSeconds = table.Column<int>(type: "integer", nullable: false),
                    TalkSeconds = table.Column<int>(type: "integer", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Version = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Calls", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "CallSyncs",
                schema: "telephony",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false),
                    RecentUntil = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    HistoryCursor = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    HistoryCompletedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    EmptyDaysInRow = table.Column<int>(type: "integer", nullable: false),
                    LastRunAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    LastError = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    Version = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CallSyncs", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "InternalLines",
                schema: "telephony",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Number = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    StaffUserId = table.Column<int>(type: "integer", nullable: false),
                    StaffName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Version = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InternalLines", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Calls_BinotelCallId",
                schema: "telephony",
                table: "Calls",
                column: "BinotelCallId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Calls_ExternalKey_StartedAt",
                schema: "telephony",
                table: "Calls",
                columns: new[] { "ExternalKey", "StartedAt" },
                descending: new[] { false, true });

            migrationBuilder.CreateIndex(
                name: "IX_Calls_InternalNumber",
                schema: "telephony",
                table: "Calls",
                column: "InternalNumber");

            migrationBuilder.CreateIndex(
                name: "IX_InternalLines_Number",
                schema: "telephony",
                table: "InternalLines",
                column: "Number",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Calls",
                schema: "telephony");

            migrationBuilder.DropTable(
                name: "CallSyncs",
                schema: "telephony");

            migrationBuilder.DropTable(
                name: "InternalLines",
                schema: "telephony");
        }
    }
}
