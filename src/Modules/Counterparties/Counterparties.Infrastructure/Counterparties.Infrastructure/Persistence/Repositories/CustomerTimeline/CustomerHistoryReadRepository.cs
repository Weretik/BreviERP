using Ardalis.Specification.EntityFrameworkCore;
using Counterparties.Application.Abstractions.Customers;
using Counterparties.Domain.Customers.History;

namespace Counterparties.Infrastructure.Persistence.Repositories.CustomerTimeline;

public sealed class CustomerHistoryReadRepository(CounterpartiesDbContext db)
    : RepositoryBase<CustomerChange>(db), ICustomerHistoryReadRepository;
