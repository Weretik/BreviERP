using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Crm.Infrastructure.Persistence.Migrations
{
    /// <summary>
    /// CP-001 release 1 (expand): clients moved to the Counterparties module (schema counterparties), so CrmDbContext no
    /// longer maps crm."Customers", "CustomerContacts", "ContactChannels", "CustomerExternalIdentities" and
    /// "MutationRequests". Hand-edited to change nothing in the database: the old tables stay so a rollback to the previous
    /// release still finds them; release 2 drops them (DropLegacyCustomerTables).
    /// </summary>
    public partial class MoveCustomersToCounterparties : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
        }
    }
}
