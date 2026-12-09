namespace Counterparties.Contracts.Suppliers;

/// <summary>
/// A port that Counterparties declares and a module that stores supplier ids implements (ADR-0019), such as Reference for
/// fabrics and accessories. A supplier in use is not deleted: the rows would point at nothing (CP-001 R-04).
/// </summary>
public interface ISupplierUsageSource
{
    /// <summary>Whether any row of this module refers to the supplier.</summary>
    Task<bool> IsUsedAsync(int supplierId, CancellationToken cancellationToken);
}
