namespace Counterparties.Application.Features.Customers.Queries.GetCustomerFileContent;

/// <summary>Opens or downloads a file of a client card (CP-003 R-09).</summary>
public sealed record GetCustomerFileContentQuery(Guid CustomerId, Guid FileId) : IQuery<Result<CustomerFileContent>>;
