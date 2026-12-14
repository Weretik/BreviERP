using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Deals.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddDealRetroBonusStagesStaff : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "DeletedAt",
                schema: "deals",
                table: "Deals",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ResponsibleUserId",
                schema: "deals",
                table: "Deals",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "RetroBonus",
                schema: "deals",
                table: "Deals",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.CreateTable(
                name: "DealStages",
                schema: "deals",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    Position = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DealStages", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Deals_ResponsibleUserId",
                schema: "deals",
                table: "Deals",
                column: "ResponsibleUserId");

            migrationBuilder.CreateIndex(
                name: "IX_DealStages_Name",
                schema: "deals",
                table: "DealStages",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_DealStages_Position",
                schema: "deals",
                table: "DealStages",
                column: "Position");

            // DEAL-003 D2: «Етапи угод» start with the stages already used, each once (case ignored), sorted by name.
            migrationBuilder.Sql("""
                INSERT INTO deals."DealStages" ("Id", "Name", "Position")
                SELECT gen_random_uuid(), s."Name", row_number() OVER (ORDER BY lower(s."Name"), s."Name")
                FROM (
                    SELECT DISTINCT ON (lower("StageName")) "StageName" AS "Name"
                    FROM deals."Deals"
                    WHERE "StageName" IS NOT NULL
                    ORDER BY lower("StageName"), "StageName"
                ) AS s;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "DealStages",
                schema: "deals");

            migrationBuilder.DropIndex(
                name: "IX_Deals_ResponsibleUserId",
                schema: "deals",
                table: "Deals");

            migrationBuilder.DropColumn(
                name: "DeletedAt",
                schema: "deals",
                table: "Deals");

            migrationBuilder.DropColumn(
                name: "ResponsibleUserId",
                schema: "deals",
                table: "Deals");

            migrationBuilder.DropColumn(
                name: "RetroBonus",
                schema: "deals",
                table: "Deals");
        }
    }
}
