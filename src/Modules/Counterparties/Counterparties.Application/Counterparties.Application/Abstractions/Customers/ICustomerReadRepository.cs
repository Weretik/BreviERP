using Ardalis.Specification;
using Counterparties.Domain.Customers;

namespace Counterparties.Application.Abstractions.Customers;

public interface ICustomerReadRepository : IReadRepositoryBase<Customer>;
