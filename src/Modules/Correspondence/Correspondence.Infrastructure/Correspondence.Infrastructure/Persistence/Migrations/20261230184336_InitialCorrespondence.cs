using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Correspondence.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialCorrespondence : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "correspondence");

            migrationBuilder.AlterDatabase()
                .Annotation("Npgsql:PostgresExtension:pg_trgm", ",,");

            migrationBuilder.CreateTable(
                name: "Letters",
                schema: "correspondence",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Key = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    SentAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Direction = table.Column<short>(type: "smallint", nullable: false),
                    Subject = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    Snippet = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    Body = table.Column<string>(type: "text", nullable: false),
                    Correspondents = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    HasFiles = table.Column<bool>(type: "boolean", nullable: false),
                    Placement = table.Column<short>(type: "smallint", nullable: false),
                    AttachedCustomerId = table.Column<long>(type: "bigint", nullable: true),
                    AttachedLeadId = table.Column<long>(type: "bigint", nullable: true),
                    PlacedBy = table.Column<int>(type: "integer", nullable: true),
                    PlacedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Version = table.Column<int>(type: "integer", nullable: false),
                    SearchText = table.Column<string>(type: "text", nullable: true, computedColumnSql: "replace(replace(lower(coalesce(\"Subject\", '') || ' ' || coalesce(\"Correspondents\", '')), '’', ''''), 'ʼ', '''')", stored: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Letters", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Mailboxes",
                schema: "correspondence",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OwnerId = table.Column<int>(type: "integer", nullable: false),
                    OwnerName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Address = table.Column<string>(type: "character varying(254)", maxLength: 254, nullable: false),
                    ProtectedRefreshToken = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    NeedsReconnect = table.Column<bool>(type: "boolean", nullable: false),
                    ConnectedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    RecentUntil = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    HistoryCursor = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    HistoryFloor = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    LastRunAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    LastError = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Version = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Mailboxes", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "OutboxMessages",
                schema: "correspondence",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Type = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Payload = table.Column<string>(type: "jsonb", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Attempts = table.Column<int>(type: "integer", nullable: false),
                    NextAttemptAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ProcessedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    LastError = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OutboxMessages", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "LetterAddresses",
                schema: "correspondence",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Role = table.Column<short>(type: "smallint", nullable: false),
                    Address = table.Column<string>(type: "character varying(254)", maxLength: 254, nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    IsCounterpart = table.Column<bool>(type: "boolean", nullable: false),
                    LetterId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LetterAddresses", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LetterAddresses_Letters_LetterId",
                        column: x => x.LetterId,
                        principalSchema: "correspondence",
                        principalTable: "Letters",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "LetterAttachments",
                schema: "correspondence",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    PartId = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    FileName = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    ContentType = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    Size = table.Column<long>(type: "bigint", nullable: false),
                    IsInline = table.Column<bool>(type: "boolean", nullable: false),
                    LetterId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LetterAttachments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LetterAttachments_Letters_LetterId",
                        column: x => x.LetterId,
                        principalSchema: "correspondence",
                        principalTable: "Letters",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "LetterCopies",
                schema: "correspondence",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    MailboxId = table.Column<Guid>(type: "uuid", nullable: false),
                    GmailId = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    IsSource = table.Column<bool>(type: "boolean", nullable: false),
                    LetterId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LetterCopies", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LetterCopies_Letters_LetterId",
                        column: x => x.LetterId,
                        principalSchema: "correspondence",
                        principalTable: "Letters",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_LetterAddresses_Address",
                schema: "correspondence",
                table: "LetterAddresses",
                column: "Address",
                filter: "\"IsCounterpart\"");

            migrationBuilder.CreateIndex(
                name: "IX_LetterAddresses_LetterId",
                schema: "correspondence",
                table: "LetterAddresses",
                column: "LetterId");

            migrationBuilder.CreateIndex(
                name: "IX_LetterAttachments_LetterId",
                schema: "correspondence",
                table: "LetterAttachments",
                column: "LetterId");

            migrationBuilder.CreateIndex(
                name: "IX_LetterCopies_LetterId",
                schema: "correspondence",
                table: "LetterCopies",
                column: "LetterId");

            migrationBuilder.CreateIndex(
                name: "IX_LetterCopies_MailboxId_GmailId",
                schema: "correspondence",
                table: "LetterCopies",
                columns: new[] { "MailboxId", "GmailId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Letters_AttachedCustomerId",
                schema: "correspondence",
                table: "Letters",
                column: "AttachedCustomerId",
                filter: "\"AttachedCustomerId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Letters_AttachedLeadId",
                schema: "correspondence",
                table: "Letters",
                column: "AttachedLeadId",
                filter: "\"AttachedLeadId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Letters_Key",
                schema: "correspondence",
                table: "Letters",
                column: "Key",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Letters_SearchText",
                schema: "correspondence",
                table: "Letters",
                column: "SearchText")
                .Annotation("Npgsql:IndexMethod", "gin")
                .Annotation("Npgsql:IndexOperators", new[] { "gin_trgm_ops" });

            migrationBuilder.CreateIndex(
                name: "IX_Letters_SentAt",
                schema: "correspondence",
                table: "Letters",
                column: "SentAt",
                descending: new bool[0]);

            migrationBuilder.CreateIndex(
                name: "IX_Mailboxes_Address",
                schema: "correspondence",
                table: "Mailboxes",
                column: "Address",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Mailboxes_OwnerId_Connected",
                schema: "correspondence",
                table: "Mailboxes",
                column: "OwnerId",
                unique: true,
                filter: "\"ProtectedRefreshToken\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_OutboxMessages_CreatedAt",
                schema: "correspondence",
                table: "OutboxMessages",
                column: "CreatedAt",
                filter: "\"ProcessedAt\" IS NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "LetterAddresses",
                schema: "correspondence");

            migrationBuilder.DropTable(
                name: "LetterAttachments",
                schema: "correspondence");

            migrationBuilder.DropTable(
                name: "LetterCopies",
                schema: "correspondence");

            migrationBuilder.DropTable(
                name: "Mailboxes",
                schema: "correspondence");

            migrationBuilder.DropTable(
                name: "OutboxMessages",
                schema: "correspondence");

            migrationBuilder.DropTable(
                name: "Letters",
                schema: "correspondence");
        }
    }
}
