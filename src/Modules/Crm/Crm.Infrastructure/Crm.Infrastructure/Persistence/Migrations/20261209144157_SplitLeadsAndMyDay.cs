using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Crm.Infrastructure.Persistence.Migrations
{
    /// <summary>
    /// LEAD-001 R-13…R-19: lead source (every existing lead is from the sheet), KeepinCRM link, manual leads with a
    /// request key, the last comment and outcome copied from the calls. Expand only: the previous release keeps working.
    /// </summary>
    public partial class SplitLeadsAndMyDay : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<int>(
                name: "SourceId",
                schema: "crm",
                table: "Leads",
                type: "integer",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "integer");

            migrationBuilder.AddColumn<long>(
                name: "KeepinCrmClientId",
                schema: "crm",
                table: "Leads",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "LastComment",
                schema: "crm",
                table: "Leads",
                type: "character varying(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "LastOutcome",
                schema: "crm",
                table: "Leads",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Note",
                schema: "crm",
                table: "Leads",
                type: "character varying(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RequestHash",
                schema: "crm",
                table: "Leads",
                type: "character varying(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "RequestId",
                schema: "crm",
                table: "Leads",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Source",
                schema: "crm",
                table: "Leads",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Sheet");

            migrationBuilder.Sql(
                """
                UPDATE crm."Leads" AS l
                SET "LastOutcome" = (SELECT c."Outcome" FROM crm."LeadCalls" AS c WHERE c."LeadId" = l."Id"
                                     ORDER BY c."At" DESC, c."Id" DESC LIMIT 1),
                    "LastComment" = (SELECT c."Comment" FROM crm."LeadCalls" AS c
                                     WHERE c."LeadId" = l."Id" AND c."Comment" IS NOT NULL
                                     ORDER BY c."At" DESC, c."Id" DESC LIMIT 1)
                WHERE l."CallCount" > 0;
                """);

            migrationBuilder.CreateIndex(
                name: "IX_Leads_KeepinCrmClientId",
                schema: "crm",
                table: "Leads",
                column: "KeepinCrmClientId",
                unique: true,
                filter: "\"KeepinCrmClientId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Leads_RequestId",
                schema: "crm",
                table: "Leads",
                column: "RequestId",
                unique: true,
                filter: "\"RequestId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Leads_Source",
                schema: "crm",
                table: "Leads",
                column: "Source");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Leads_KeepinCrmClientId",
                schema: "crm",
                table: "Leads");

            migrationBuilder.DropIndex(
                name: "IX_Leads_RequestId",
                schema: "crm",
                table: "Leads");

            migrationBuilder.DropIndex(
                name: "IX_Leads_Source",
                schema: "crm",
                table: "Leads");

            migrationBuilder.DropColumn(
                name: "KeepinCrmClientId",
                schema: "crm",
                table: "Leads");

            migrationBuilder.DropColumn(
                name: "LastComment",
                schema: "crm",
                table: "Leads");

            migrationBuilder.DropColumn(
                name: "LastOutcome",
                schema: "crm",
                table: "Leads");

            migrationBuilder.DropColumn(
                name: "Note",
                schema: "crm",
                table: "Leads");

            migrationBuilder.DropColumn(
                name: "RequestHash",
                schema: "crm",
                table: "Leads");

            migrationBuilder.DropColumn(
                name: "RequestId",
                schema: "crm",
                table: "Leads");

            migrationBuilder.DropColumn(
                name: "Source",
                schema: "crm",
                table: "Leads");

            // Leads that were never in the sheet cannot exist without the new columns.
            migrationBuilder.Sql("""DELETE FROM crm."Leads" WHERE "SourceId" IS NULL;""");

            migrationBuilder.AlterColumn<int>(
                name: "SourceId",
                schema: "crm",
                table: "Leads",
                type: "integer",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "integer",
                oldNullable: true);
        }
    }
}
