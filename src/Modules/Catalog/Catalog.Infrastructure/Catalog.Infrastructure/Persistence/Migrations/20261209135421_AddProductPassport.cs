using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Catalog.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddProductPassport : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "PassportMediaFileId",
                schema: "catalog",
                table: "Products",
                type: "integer",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Products_PassportMediaFileId",
                schema: "catalog",
                table: "Products",
                column: "PassportMediaFileId",
                filter: "\"PassportMediaFileId\" IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Products_PassportMediaFileId",
                schema: "catalog",
                table: "Products");

            migrationBuilder.DropColumn(
                name: "PassportMediaFileId",
                schema: "catalog",
                table: "Products");
        }
    }
}
