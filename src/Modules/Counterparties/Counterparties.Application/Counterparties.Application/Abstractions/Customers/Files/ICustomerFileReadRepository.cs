using Counterparties.Domain.Customers.Files;

namespace Counterparties.Application.Abstractions.Customers.Files;

/// <summary>Reads the files of client cards (CP-003); they change only through the client root.</summary>
public interface ICustomerFileReadRepository : IReadRepositoryBase<CustomerFile>;
