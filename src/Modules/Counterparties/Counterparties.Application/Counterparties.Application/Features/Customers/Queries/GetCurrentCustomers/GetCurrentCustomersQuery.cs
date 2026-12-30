namespace Counterparties.Application.Features.Customers.Queries.GetCurrentCustomers;

/// <summary>
/// The card each saved public id is now: itself, or the client it was merged into (a lead keeps the id it was converted
/// to, MAIL-001 R-04). An unknown id is left out.
/// </summary>
public sealed record GetCurrentCustomersQuery(IReadOnlyCollection<Guid> PublicIds)
    : IQuery<IReadOnlyDictionary<Guid, CurrentCustomerRow>>
{
    public const int MaxIds = 5000;
}

public sealed record CurrentCustomerRow(Guid PublicId, string Name, bool Active);
