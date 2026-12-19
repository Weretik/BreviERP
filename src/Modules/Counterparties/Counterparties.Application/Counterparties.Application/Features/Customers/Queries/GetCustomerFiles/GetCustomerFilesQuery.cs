using Counterparties.Application.Abstractions.Customers.Files;

namespace Counterparties.Application.Features.Customers.Queries.GetCustomerFiles;

/// <summary>The files of a client card that are not deleted, newest first (CP-003 R-08).</summary>
public sealed record GetCustomerFilesQuery(Guid CustomerId) : IQuery<Result<IReadOnlyList<CustomerFileView>>>;
