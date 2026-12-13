using Counterparties.Application.Abstractions.Customers;
using Counterparties.Application.Features.Customers.Shared.Specs;

namespace Counterparties.Application.Features.Customers.Queries.GetCustomerNotes;

public sealed class GetCustomerNotesHandler(ICustomerReadRepository customers, ICustomerNoteReadRepository notes)
    : IQueryHandler<GetCustomerNotesQuery, Result<IReadOnlyList<CustomerNoteView>>>
{
    public async ValueTask<Result<IReadOnlyList<CustomerNoteView>>> Handle(GetCustomerNotesQuery query,
        CancellationToken cancellationToken)
    {
        if (await CustomerVisibility.FindAsync(customers, query.CustomerId, query.Actor, cancellationToken) is not { } id)
            return Result.NotFound();
        return Result.Success<IReadOnlyList<CustomerNoteView>>(await notes.ListAsync(new CustomerNotesSpec(id), cancellationToken));
    }
}
