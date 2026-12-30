namespace ManagerPayroll.Application.Features.Months.Commands.SetPayrollDays;

/// <summary>Working days of a month and the days each manager worked (MPAY-001 R-03); null days mean the whole month.</summary>
public sealed record SetPayrollDaysCommand(string Month, int WorkDays, IReadOnlyList<ManagerDaysInput> Managers)
    : ICommand<Result>;

public sealed record ManagerDaysInput(int UserId, int? WorkedDays);
