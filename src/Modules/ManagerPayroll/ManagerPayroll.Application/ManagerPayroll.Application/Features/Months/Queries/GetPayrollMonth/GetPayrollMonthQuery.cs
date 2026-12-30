namespace ManagerPayroll.Application.Features.Months.Queries.GetPayrollMonth;

/// <summary>«Зарплата менеджерів» of a month <c>yyyy-MM</c> (MPAY-001 R-01–R-09).</summary>
public sealed record GetPayrollMonthQuery(string Month) : IQuery<Result<ManagerPayrollMonthDto>>;
