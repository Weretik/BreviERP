namespace Counterparties.Application.Features.Customers.Queries.GetCustomersByEmails;

/// <summary>
/// Every not merged client, active or not, that has one of these e-mails (MAIL-001 R-04); letter case is ignored. A
/// client with several of them is returned once for each.
/// </summary>
public sealed record GetCustomersByEmailsQuery(IReadOnlyCollection<string> Emails)
    : IQuery<IReadOnlyList<CustomerByEmailRow>>
{
    public const int MaxEmails = 5000;
}

/// <param name="Email">Lower case.</param>
public sealed record CustomerByEmailRow(string Email, Guid PublicId, string Name, bool Active);
