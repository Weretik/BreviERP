namespace Counterparties.Contracts.Suppliers;

/// <summary>«Контрагенти › Постачальники» for other modules.</summary>
public interface ISupplierDirectory
{
    /// <summary>All rows, switched-off ones included.</summary>
    Task<IReadOnlyList<SupplierInfo>> ListAsync(CancellationToken cancellationToken);

    /// <summary>The supplier with exactly this name (a fabric or accessory form picks it by name); null otherwise.</summary>
    Task<SupplierInfo?> FindByNameAsync(string name, CancellationToken cancellationToken);
}
