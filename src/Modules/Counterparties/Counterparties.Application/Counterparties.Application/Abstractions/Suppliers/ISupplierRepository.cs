using Counterparties.Domain.Suppliers;

namespace Counterparties.Application.Abstractions.Suppliers;

/// <summary>Writes of «Постачальники»: an Add, Update or Delete saves at once, as before in Reference.</summary>
public interface ISupplierRepository : IRepositoryBase<Supplier>;
