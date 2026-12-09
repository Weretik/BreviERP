namespace Counterparties.Domain.Suppliers;

/// <summary>What happened to a supplier, for «Журнал дій» (ACT-001).</summary>
public enum SupplierAction
{
    Created,
    Changed,
    Deleted,
}

/// <summary>
/// A person created, changed or deleted a supplier (ACT-001). <paramref name="NameBefore"/> is the name before a
/// change; the supplier itself carries the new one. Imports and the KeepinCRM sync suppress it.
/// </summary>
public sealed record SupplierRecorded(Supplier Supplier, SupplierAction Action, string? NameBefore = null) : IDomainEvent;
