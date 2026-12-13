using Counterparties.Domain.Customers;
using Counterparties.Domain.Customers.History;

namespace Counterparties.Application.Abstractions.Customers;

public sealed record CustomerActor(int UserId, bool IsAdmin)
{
    public bool CanAccess(Customer customer) => UserId > 0 && (IsAdmin || customer.OwnerId.Value == UserId);

    /// <summary>The staff account the card's history names for this change (CP-002 R-06).</summary>
    public ChangeAuthor Author => ChangeAuthor.Staff(new BuildingBlocks.Domain.Identifiers.People.UserId(UserId));
}
