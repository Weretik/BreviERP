using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Production.Infrastructure.Persistence.Migrations
{
    /// <summary>
    /// «Файли виробничих завдань» (CAT-020, 2026-12-09): the generated search text of a task file's name with its trigram
    /// index. Additive, so the previous release keeps working.
    /// </summary>
    public partial class IndexOrderFileSearch : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "SearchText",
                schema: "production",
                table: "OrderFiles",
                type: "text",
                nullable: true,
                computedColumnSql: "replace(replace(lower(coalesce(\"Name\", '')), '’', ''''), 'ʼ', '''')",
                stored: true);

            migrationBuilder.CreateIndex(
                name: "IX_OrderFiles_SearchText",
                schema: "production",
                table: "OrderFiles",
                column: "SearchText")
                .Annotation("Npgsql:IndexMethod", "gin")
                .Annotation("Npgsql:IndexOperators", new[] { "gin_trgm_ops" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_OrderFiles_SearchText",
                schema: "production",
                table: "OrderFiles");

            migrationBuilder.DropColumn(
                name: "SearchText",
                schema: "production",
                table: "OrderFiles");
        }
    }
}
