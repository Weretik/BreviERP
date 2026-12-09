using Ardalis.Specification;
using Counterparties.Application.Abstractions.Suppliers;
using Counterparties.Domain.Suppliers;

namespace Counterparties.Infrastructure.Persistence.Repositories;

/// <summary>
/// «Постачальники» over <see cref="CounterpartiesDbContext"/>. Add, Update and Delete only mark the change; the handler
/// saves once with <c>SaveChangesAsync</c> (database rules 3.1: repositories never save on their own).
/// </summary>
internal sealed class SupplierRepository(CounterpartiesDbContext db)
    : RepositoryBase<Supplier>(db), ISupplierRepository, ISupplierReadRepository
{
    public override Task<Supplier> AddAsync(Supplier entity, CancellationToken cancellationToken = default)
    {
        db.Suppliers.Add(entity);
        return Task.FromResult(entity);
    }

    public override Task<IEnumerable<Supplier>> AddRangeAsync(IEnumerable<Supplier> entities,
        CancellationToken cancellationToken = default)
    {
        var list = entities.ToList();
        db.Suppliers.AddRange(list);
        return Task.FromResult<IEnumerable<Supplier>>(list);
    }

    public override Task<int> UpdateAsync(Supplier entity, CancellationToken cancellationToken = default)
    {
        db.Suppliers.Update(entity);
        return Task.FromResult(0);
    }

    public override Task<int> UpdateRangeAsync(IEnumerable<Supplier> entities, CancellationToken cancellationToken = default)
    {
        db.Suppliers.UpdateRange(entities);
        return Task.FromResult(0);
    }

    public override Task<int> DeleteAsync(Supplier entity, CancellationToken cancellationToken = default)
    {
        db.Suppliers.Remove(entity);
        return Task.FromResult(0);
    }

    public override Task<int> DeleteRangeAsync(IEnumerable<Supplier> entities, CancellationToken cancellationToken = default)
    {
        db.Suppliers.RemoveRange(entities);
        return Task.FromResult(0);
    }

    public override async Task<int> DeleteRangeAsync(ISpecification<Supplier> specification,
        CancellationToken cancellationToken = default)
    {
        var entities = await ListAsync(specification, cancellationToken);
        db.Suppliers.RemoveRange(entities);
        return 0;
    }
}
