using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Crm.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class EmbroiderySingleMarkup : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Client correction 44 (2026-12-13): «Категорія 1» and «Категорія 2» become one price «Ціна» with a 100 %
            // markup. Saved calculations keep their prices and category names; only the settings change.
            migrationBuilder.Sql("""
                UPDATE crm."EmbroiderySettings"
                SET "Content" = jsonb_set("Content", '{markups}',
                    jsonb_build_array(jsonb_build_object('name', 'Ціна', 'percent', 100)))
                WHERE jsonb_array_length("Content"->'markups') <> 1;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // The two categories come back with their defaults of 2026-11-08.
            migrationBuilder.Sql("""
                UPDATE crm."EmbroiderySettings"
                SET "Content" = jsonb_set("Content", '{markups}', jsonb_build_array(
                    jsonb_build_object('name', 'Категорія 1', 'percent', 90),
                    jsonb_build_object('name', 'Категорія 2', 'percent', 120)))
                WHERE jsonb_array_length("Content"->'markups') = 1;
                """);
        }
    }
}
