using BuildingBlocks.Domain.Identifiers.People;
using Counterparties.Domain.Customers;
using Counterparties.Domain.Customers.Notes;

namespace Counterparties.Application.Features.Customers.Queries.GetCustomerNotes;

/// <summary>A client's notes that are not deleted, newest first (undated last), at most <see cref="Customer.MaxNotes"/>.</summary>
internal sealed class CustomerNotesSpec : Specification<CustomerNote, CustomerNoteView>
{
    public CustomerNotesSpec(CustomerId customerId)
    {
        Query.AsNoTracking().Where(x => x.CustomerId == customerId && x.DeletedAt == null)
            .OrderByDescending(x => x.WrittenAt.HasValue).ThenByDescending(x => x.WrittenAt).ThenByDescending(x => x.Id)
            .Take(Customer.MaxNotes);
        Query.Select(x => new CustomerNoteView(x.PublicId, x.Text,
            x.SourceKey != null && x.SourceKey.StartsWith("keepincrm:") ? "keepincrm" : "brevi", x.WrittenAt, x.AuthorName,
            x.EditedAt, x.EditedByName));
    }
}
