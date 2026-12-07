using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Content.Infrastructure.Persistence.Migrations
{
    /// <summary>
    /// Ukrainian pages of the new site lose the <c>/uk</c> prefix (2026-12-07): <c>/uk/catalog/x</c> is now
    /// <c>/catalog/x</c>, the home page is <c>/</c>, Russian pages stay under <c>/ru</c>. Targets drop the prefix; an
    /// old address under <c>/uk</c> (made by a page address change) drops it too, unless the same address without it
    /// already has its own redirect, which wins; a redirect that would lead to itself is removed.
    /// </summary>
    public partial class DropUkrainianPrefixFromRedirects : Migration
    {
        private const string Table = @"content.""SiteRedirects""";

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql($@"UPDATE {Table}
SET ""ToPath"" = CASE WHEN ""ToPath"" = '/uk' THEN '/' ELSE substr(""ToPath"", 4) END
WHERE ""ToPath"" = '/uk' OR ""ToPath"" LIKE '/uk/%';

DELETE FROM {Table} AS prefixed
WHERE prefixed.""FromPath"" = '/uk'
   OR (prefixed.""FromPath"" LIKE '/uk/%' AND EXISTS (
        SELECT 1 FROM {Table} AS plain WHERE plain.""FromPath"" = substr(prefixed.""FromPath"", 4)));

UPDATE {Table}
SET ""FromPath"" = substr(""FromPath"", 4)
WHERE ""FromPath"" LIKE '/uk/%';

DELETE FROM {Table} WHERE ""FromPath"" = ""ToPath"";");
        }

        /// <inheritdoc />
        /// <remarks>
        /// Gives Ukrainian targets the prefix back. Old addresses are left as they are: after <see cref="Up"/> an
        /// address that had the prefix cannot be told from an old-site address, and removed rows do not come back.
        /// </remarks>
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql($@"UPDATE {Table}
SET ""ToPath"" = CASE WHEN ""ToPath"" = '/' THEN '/uk' ELSE '/uk' || ""ToPath"" END
WHERE ""ToPath"" <> '/ru' AND ""ToPath"" NOT LIKE '/ru/%';");
        }
    }
}
