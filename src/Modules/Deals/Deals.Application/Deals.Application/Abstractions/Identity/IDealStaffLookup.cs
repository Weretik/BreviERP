namespace Deals.Application.Abstractions.Identity;

/// <summary>
/// The employees a deal may have as its responsible (DEAL-003 D3): active Brevi staff with the role Manager or Admin.
/// </summary>
public interface IDealStaffLookup
{
    /// <summary>All of them, by name.</summary>
    Task<IReadOnlyList<DealStaffMember>> ListAsync(CancellationToken cancellationToken);

    /// <summary>One of them; null when the account is unknown, blocked or has neither role.</summary>
    Task<DealStaffMember?> FindActiveAsync(int userId, CancellationToken cancellationToken);
}

/// <summary>
/// An employee a deal can be given to: the staff account id, the name shown and whether it is a manager (DEAL-004 R-06).
/// </summary>
public sealed record DealStaffMember(int Id, string Name, bool IsManager = false);
