using Ardalis.Specification;
using Counterparties.Domain.Customers.History;

namespace Counterparties.Application.Abstractions.Customers;

/// <summary>Reads the history lines of client cards (CP-002 R-07); they are never written through it.</summary>
public interface ICustomerHistoryReadRepository : IReadRepositoryBase<CustomerChange>;
