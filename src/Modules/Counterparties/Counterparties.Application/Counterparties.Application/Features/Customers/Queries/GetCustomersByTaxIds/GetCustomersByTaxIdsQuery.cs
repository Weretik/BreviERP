namespace Counterparties.Application.Features.Customers.Queries.GetCustomersByTaxIds;

/// <summary>
/// Active clients with a legal entity whose ЄДРПОУ/ІПН is one of these codes, merged ones never; a code of two clients
/// gives both, so the caller sees that it is ambiguous (CP-004 R-04); for another module that recognises who
/// paid by the code in a bank statement (for example the statement import of «Бухгалтерія»).
/// </summary>
public sealed record GetCustomersByTaxIdsQuery(IReadOnlyCollection<string> TaxIds) : IQuery<IReadOnlyList<CustomerTaxIdMatch>>;
