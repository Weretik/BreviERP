namespace Counterparties.Application.Abstractions.Customers.Staff;

/// <summary>
/// Who may be a client's «Відповідальний менеджер» (CP-002 R-10): active Brevi staff with the role Manager or Admin, the
/// same people deals offer as «Відповідальний», read from Identity.
/// </summary>
public interface ICustomerStaffLookup
{
    Task<IReadOnlyList<CustomerStaffMember>> ListAsync(CancellationToken cancellationToken);

    /// <summary>The account when it is active and may be responsible; null otherwise.</summary>
    Task<CustomerStaffMember?> FindActiveAsync(int userId, CancellationToken cancellationToken);
}
