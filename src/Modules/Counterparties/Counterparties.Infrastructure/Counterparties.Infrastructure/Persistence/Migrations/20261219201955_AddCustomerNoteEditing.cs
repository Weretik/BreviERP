using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Counterparties.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddCustomerNoteEditing : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "DeletedAt",
                schema: "counterparties",
                table: "CustomerNotes",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "DeletedByName",
                schema: "counterparties",
                table: "CustomerNotes",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "EditedAt",
                schema: "counterparties",
                table: "CustomerNotes",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "EditedByName",
                schema: "counterparties",
                table: "CustomerNotes",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DeletedAt",
                schema: "counterparties",
                table: "CustomerNotes");

            migrationBuilder.DropColumn(
                name: "DeletedByName",
                schema: "counterparties",
                table: "CustomerNotes");

            migrationBuilder.DropColumn(
                name: "EditedAt",
                schema: "counterparties",
                table: "CustomerNotes");

            migrationBuilder.DropColumn(
                name: "EditedByName",
                schema: "counterparties",
                table: "CustomerNotes");
        }
    }
}
