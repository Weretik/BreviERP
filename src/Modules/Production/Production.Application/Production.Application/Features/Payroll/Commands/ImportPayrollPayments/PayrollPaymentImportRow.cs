namespace Production.Application.Features.Payroll.Commands.ImportPayrollPayments;

/// <summary>payroll-payments.json of the old «Цех»: the payments made there, worker by worker.</summary>
public sealed record PayrollPaymentImportInput(IReadOnlyList<PayrollPaymentImportRow> Rows);

/// <summary>A payment of the old «Цех».</summary>
/// <param name="LegacyId">Unique in the old system; a repeat of the file skips payments already moved.</param>
/// <param name="Month">«РРРР-ММ» the payment is for; null takes the month of <paramref name="PaidOn"/>.</param>
/// <param name="Kind">Advance, Card, Cash or Other; null is Other.</param>
/// <param name="At">When it was entered there; null is the moment of the import.</param>
public sealed record PayrollPaymentImportRow(
    string LegacyId,
    string EmployeeName,
    string? Month,
    DateOnly PaidOn,
    string? Kind,
    decimal Amount,
    string? Comment,
    DateTimeOffset? At,
    DateTimeOffset? VoidedAt,
    string? VoidReason);
