namespace Counterparties.Contracts.Suppliers;

/// <summary>
/// The supplier named in a sheet row, found the way the KeepinCRM sync links names (case, punctuation and ТОВ/ФОП
/// ignored); an empty name means «Не вказано». A name no supplier has becomes a new manual supplier.
/// </summary>
public interface ISupplierRegistry
{
    /// <summary>
    /// Resolves every name. With <paramref name="createMissing"/> false nothing is saved and a new name gets the id it
    /// would get; with true the new suppliers are saved, so a repeat resolves the same names to the same ids.
    /// </summary>
    Task<SupplierNameResolution> ResolveAsync(IReadOnlyCollection<string?> names, bool createMissing,
        CancellationToken cancellationToken);
}

/// <summary>
/// The supplier id of each resolved name (the key is the name as given, an empty or null name is the empty key) and
/// the names of the suppliers that are new (planned or just created).
/// </summary>
public sealed record SupplierNameResolution(IReadOnlyDictionary<string, int> Ids, IReadOnlyList<string> NewSuppliers)
{
    public int IdOf(string? name) => Ids[name?.Trim() ?? string.Empty];
}
