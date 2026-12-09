using Counterparties.Domain.Customers;

namespace Counterparties.Application.Abstractions.Customers;

public sealed record CustomerActor(int UserId, bool IsAdmin)
{
    public bool CanAccess(Customer customer) => UserId > 0 && (IsAdmin || customer.OwnerId.Value == UserId);
}
