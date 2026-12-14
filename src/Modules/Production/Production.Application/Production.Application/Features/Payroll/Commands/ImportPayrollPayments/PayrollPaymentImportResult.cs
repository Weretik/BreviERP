namespace Production.Application.Features.Payroll.Commands.ImportPayrollPayments;

/// <param name="Action">created, unchanged or error.</param>
public sealed record PayrollPaymentImportLine(
    string LegacyId, string EmployeeName, string Month, DateOnly PaidOn, decimal Amount, string Action, string? Error);

public sealed record PayrollPaymentImportResult(
    bool DryRun, int Created, int Unchanged, int Errors, IReadOnlyList<PayrollPaymentImportLine> Lines);
