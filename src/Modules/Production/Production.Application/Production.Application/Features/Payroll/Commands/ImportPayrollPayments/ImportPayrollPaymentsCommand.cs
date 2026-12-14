using Production.Application.Features.Orders.Shared.Access;

namespace Production.Application.Features.Payroll.Commands.ImportPayrollPayments;

/// <summary>
/// Moves the payments of the old «Цех» into «Зарплата» (PRD-D79): each with its worker, month, day, kind and amount,
/// so the history stays and a paid month owes nothing. All or nothing; a repeat skips payments already moved.
/// </summary>
public sealed record ImportPayrollPaymentsCommand(ProductionActor Actor, IReadOnlyList<PayrollPaymentImportRow> Rows,
    bool DryRun) : ICommand<Result<PayrollPaymentImportResult>>;
