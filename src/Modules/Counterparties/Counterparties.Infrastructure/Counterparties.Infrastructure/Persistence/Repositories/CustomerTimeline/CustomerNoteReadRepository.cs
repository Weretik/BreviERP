using Ardalis.Specification.EntityFrameworkCore;
using Counterparties.Application.Abstractions.Customers;
using Counterparties.Domain.Customers.Notes;

namespace Counterparties.Infrastructure.Persistence.Repositories.CustomerTimeline;

public sealed class CustomerNoteReadRepository(CounterpartiesDbContext db)
    : RepositoryBase<CustomerNote>(db), ICustomerNoteReadRepository;
