using Counterparties.Domain.Suppliers;

namespace Counterparties.Application.Abstractions.Suppliers;

/// <summary>
/// Writes of «Постачальники»: Add, Update and Delete only mark the change; a handler calls <c>SaveChangesAsync</c>
/// once at the end (one command, one save).
/// </summary>
public interface ISupplierRepository : IRepositoryBase<Supplier>;
