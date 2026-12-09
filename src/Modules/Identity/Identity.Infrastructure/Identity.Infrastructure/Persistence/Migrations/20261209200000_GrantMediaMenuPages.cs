using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Identity.Infrastructure.Migrations
{
    /// <summary>
    /// Data only (CAT-020, 2026-12-09): «Паспорти моделей» and «Файли виробничих завдань» became pages of their own in
    /// the menu group «Медіатека». Every saved role that saw «Бібліотека фото» keeps seeing passports, and every saved
    /// role that saw «Виробничі завдання» sees the task files, so nobody loses a page they had. A role that already has
    /// the new key is left as it is. The previous release drops the unknown keys when it reads rights.
    /// </summary>
    public partial class GrantMediaMenuPages : Migration
    {
        private const int View = 1;

        private static readonly (string Page, string From)[] Pages =
        [
            ("model-passports", "media"),
            ("production-files", "production-orders")
        ];

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            foreach (var (page, from) in Pages)
            {
                migrationBuilder.Sql($$"""
                    UPDATE identity.role_access
                    SET grants = jsonb_set(grants, '{{{page}}}', '{{View}}'),
                        version = version + 1
                    WHERE grants ? '{{from}}' AND ((grants->>'{{from}}')::int & {{View}}) = {{View}}
                      AND NOT grants ? '{{page}}';
                    """);
            }
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Nothing to undo: with the old catalogue the new keys are dropped when rights are read.
        }
    }
}
