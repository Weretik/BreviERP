using Counterparties.Infrastructure.Persistence;
using Ardalis.Specification.EntityFrameworkCore;
using Counterparties.Domain.Customers;
using Counterparties.Application.Abstractions.Customers;

namespace Counterparties.Infrastructure.Persistence.Repositories.Customers;

public sealed class CustomerReadRepository(CounterpartiesDbContext db) : RepositoryBase<Customer>(db), ICustomerReadRepository;
