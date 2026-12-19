using Ardalis.Specification.EntityFrameworkCore;
using Counterparties.Application.Abstractions.Customers.Files;
using Counterparties.Domain.Customers.Files;

namespace Counterparties.Infrastructure.Persistence.Repositories.CustomerFiles;

public sealed class CustomerFileReadRepository(CounterpartiesDbContext db)
    : RepositoryBase<CustomerFile>(db), ICustomerFileReadRepository;
