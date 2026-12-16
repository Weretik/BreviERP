using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Reference.Infrastructure.Persistence.Migrations
{
    /// <summary>
    /// CP-001 release 1 (expand): suppliers now live in counterparties."Suppliers", another schema, so the fabric and
    /// accessory rows keep their supplier id column and its index but lose the foreign key. reference."Suppliers" is kept
    /// on purpose (hand-edited: no DropTable) so a rollback to the previous release still finds it; release 2 drops it
    /// (DropLegacySuppliersTable).
    /// </summary>
    public partial class MoveSuppliersToCounterparties : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_FabricsReference_Suppliers_ProviderId",
                schema: "reference",
                table: "FabricsReference");

            migrationBuilder.DropForeignKey(
                name: "FK_GarmentAccessoriesReference_Suppliers_SupplierId",
                schema: "reference",
                table: "GarmentAccessoriesReference");
        }

        /// <summary>
        /// Puts the foreign keys back. Before this, copy the suppliers created after the deploy back into
        /// reference."Suppliers" (the rollback runbook of CP-001), or the keys cannot be added.
        /// </summary>
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddForeignKey(
                name: "FK_FabricsReference_Suppliers_ProviderId",
                schema: "reference",
                table: "FabricsReference",
                column: "ProviderId",
                principalSchema: "reference",
                principalTable: "Suppliers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_GarmentAccessoriesReference_Suppliers_SupplierId",
                schema: "reference",
                table: "GarmentAccessoriesReference",
                column: "SupplierId",
                principalSchema: "reference",
                principalTable: "Suppliers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
