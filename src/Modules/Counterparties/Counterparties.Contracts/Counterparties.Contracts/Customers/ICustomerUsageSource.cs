namespace Counterparties.Contracts.Customers;

/// <summary>
/// A port that Counterparties declares and a module that stores clients' internal ids implements (ADR-0019), such as
/// Crm for КП: the KeepinCRM client sync hides a client in use instead of deleting it.
/// </summary>
public interface ICustomerUsageSource
{
    /// <summary>Internal ids of the clients this module refers to.</summary>
    Task<IReadOnlyCollection<long>> ListUsedCustomerIdsAsync(CancellationToken cancellationToken);
}
