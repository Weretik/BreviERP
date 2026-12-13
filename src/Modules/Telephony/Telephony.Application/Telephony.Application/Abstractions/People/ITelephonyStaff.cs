namespace Telephony.Application.Abstractions.People;

/// <summary>Staff of Brevi for internal numbers (TEL-001 R-09); adapter over Identity.</summary>
public interface ITelephonyStaff
{
    /// <summary>Active users with the Admin or Manager role, by name.</summary>
    Task<IReadOnlyList<TelephonyStaffMember>> ListAsync(CancellationToken cancellationToken);

    /// <summary>The active (not blocked) user with this id, whatever the role; null otherwise.</summary>
    Task<TelephonyStaffMember?> FindActiveAsync(int userId, CancellationToken cancellationToken);
}
