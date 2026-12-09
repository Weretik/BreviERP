using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Media.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddMediaFileKind : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Kind",
                schema: "media",
                table: "Files",
                type: "integer",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<int>(
                name: "PageCount",
                schema: "media",
                table: "Files",
                type: "integer",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Files_Kind_Id",
                schema: "media",
                table: "Files",
                columns: new[] { "Kind", "Id" });

            // The system folder of model passports (CAT-020) exists before the first bulk drop, so parallel PDF
            // uploads never race to create it twice.
            migrationBuilder.Sql("""
                INSERT INTO media."Folders" ("Name", "ParentId", "CreatedAt", "UpdatedAt")
                SELECT 'Паспорти моделей', NULL, now(), now()
                WHERE NOT EXISTS (
                    SELECT 1 FROM media."Folders" WHERE "ParentId" IS NULL AND lower("Name") = lower('Паспорти моделей'));
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Files_Kind_Id",
                schema: "media",
                table: "Files");

            migrationBuilder.DropColumn(
                name: "Kind",
                schema: "media",
                table: "Files");

            migrationBuilder.DropColumn(
                name: "PageCount",
                schema: "media",
                table: "Files");
        }
    }
}
