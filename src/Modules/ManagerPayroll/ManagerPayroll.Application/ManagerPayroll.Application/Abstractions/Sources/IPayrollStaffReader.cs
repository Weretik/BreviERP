namespace ManagerPayroll.Application.Abstractions.Sources;

/// <summary>The managers a salary is counted for (MPAY-001 R-05), through Identity.</summary>
public interface IPayrollStaffReader
{
    /// <summary>Active employees with the role Manager, and those of <paramref name="alsoIds"/> with it even if blocked; by name.</summary>
    Task<IReadOnlyList<PayrollManager>> ListAsync(IReadOnlyCollection<UserId> alsoIds, CancellationToken cancellationToken);
}

public sealed record PayrollManager(UserId Id, string Name);
