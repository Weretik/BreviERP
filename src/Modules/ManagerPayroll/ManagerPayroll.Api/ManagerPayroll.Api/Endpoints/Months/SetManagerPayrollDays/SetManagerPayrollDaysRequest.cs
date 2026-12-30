namespace ManagerPayroll.Api.Endpoints.Months.SetManagerPayrollDays;

/// <summary>Working days of the month and the days worked by the named managers; the others stay as they are.</summary>
public sealed record SetManagerPayrollDaysRequest(int WorkDays, IReadOnlyList<ManagerWorkedDaysRequest> Managers);

/// <param name="WorkedDays">Null means every working day of the month.</param>
public sealed record ManagerWorkedDaysRequest(int UserId, int? WorkedDays);
