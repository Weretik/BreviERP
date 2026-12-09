using Counterparties.Domain.Suppliers;

namespace Counterparties.Application.Abstractions.Suppliers;

/// <summary>Reads of «Постачальники» through specifications that project with AsNoTracking.</summary>
public interface ISupplierReadRepository : IReadRepositoryBase<Supplier>;
