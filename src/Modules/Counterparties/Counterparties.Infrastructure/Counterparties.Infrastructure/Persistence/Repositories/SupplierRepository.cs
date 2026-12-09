using Counterparties.Application.Abstractions.Suppliers;
using Counterparties.Domain.Suppliers;

namespace Counterparties.Infrastructure.Persistence.Repositories;

internal sealed class SupplierRepository(CounterpartiesDbContext db)
    : RepositoryBase<Supplier>(db), ISupplierRepository, ISupplierReadRepository;
