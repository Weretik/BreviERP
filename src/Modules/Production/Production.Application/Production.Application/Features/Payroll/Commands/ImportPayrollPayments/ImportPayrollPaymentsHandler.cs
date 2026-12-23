using System.Text;
using System.Security.Cryptography;
using BuildingBlocks.Application.Idempotency;
using BuildingBlocks.Domain;
using Production.Application.Abstractions;
using Production.Application.Features.Payroll.Shared;
using Production.Domain;
using Production.Domain.Payroll;

namespace Production.Application.Features.Payroll.Commands.ImportPayrollPayments;

public sealed class ImportPayrollPaymentsHandler(IProductionDbContext db, TimeProvider clock)
    : ICommandHandler<ImportPayrollPaymentsCommand, Result<PayrollPaymentImportResult>>
{
    private const string Transfer = "Перенесення зі старого «Цеху»";

    /// <summary>The request id of a moved payment comes from its old id, so the unique index stops a second copy.</summary>
    public static Guid RequestIdOf(string legacyId) =>
        new(SHA256.HashData(Encoding.UTF8.GetBytes($"payroll-payment:{legacyId.Trim()}")).AsSpan(0, 16));

    public async ValueTask<Result<PayrollPaymentImportResult>> Handle(ImportPayrollPaymentsCommand command,
        CancellationToken cancellationToken)
    {
        if (!command.Actor.CanPay) return Result<PayrollPaymentImportResult>.Forbidden(PayrollMessages.CannotPay);

        var employees = (await db.Employees.AsNoTracking().ToListAsync(cancellationToken))
            .GroupBy(x => x.NameKey).ToDictionary(g => g.Key, g => g.OrderByDescending(x => x.IsActive).First());
        var ids = command.Rows.Select(x => RequestIdOf(x.LegacyId)).ToArray();
        var moved = (await db.PayrollPayments.AsNoTracking().Where(x => x.RequestId != null && ids.Contains(x.RequestId.Value))
            .Select(x => x.RequestId!.Value).ToListAsync(cancellationToken)).ToHashSet();
        var closed = (await db.PayrollMonths.AsNoTracking().Where(x => x.ClosedAt != null).Select(x => x.Month)
            .ToListAsync(cancellationToken)).ToHashSet();
        var current = PayrollMonths.Current(clock);
        var now = clock.GetUtcNow();

        var lines = new List<PayrollPaymentImportLine>();
        var payments = new List<PayrollPayment>();
        foreach (var row in command.Rows)
        {
            var legacyId = row.LegacyId.Trim();
            var requestId = RequestIdOf(legacyId);
            var month = row.Month is { } text && PayrollMonths.TryParse(text, out var given) ? given : PayrollMonths.Of(row.PaidOn);
            PayrollPaymentImportLine Line(string action, string? error) => new(legacyId, row.EmployeeName.Trim(),
                PayrollMonths.Format(month), row.PaidOn, row.Amount, action, error);

            if (moved.Contains(requestId) || payments.Any(x => x.RequestId == requestId))
            {
                lines.Add(Line("unchanged", null));
                continue;
            }

            var error = !employees.ContainsKey(ProductionText.Key(row.EmployeeName))
                    ? "Працівника немає в «Працівники цеху»: спершу перенесіть працівників."
                : month > current ? PayrollMessages.FutureMonth
                : closed.Contains(month) ? PayrollErrors.MonthClosed().Message
                : row.VoidedAt is not null && string.IsNullOrWhiteSpace(row.VoidReason) ? "Скасований запис без причини."
                : null;
            if (error is not null)
            {
                lines.Add(Line("error", error));
                continue;
            }

            var employee = employees[ProductionText.Key(row.EmployeeName)];
            var kind = row.Kind is null ? PayrollPaymentKind.Other : Enum.Parse<PayrollPaymentKind>(row.Kind);
            var payment = PayrollPayment.Create(new PayrollEntryTarget(month, employee.Id, employee.FullName),
                row.PaidOn, kind, row.Amount, row.Comment, Transfer, row.At ?? now,
                RequestKey.Create(requestId, RequestKeys.Hash(row with { LegacyId = legacyId })));
            var voided = payment.IsSuccess && row.VoidedAt is { } voidedAt
                ? payment.Value.Void(row.VoidReason!, Transfer, voidedAt)
                : DomainResult.Success();
            if ((payment.IsFailure ? payment.Error : voided.Error) is { } invalid)
            {
                lines.Add(Line("error", invalid.Message));
                continue;
            }

            payments.Add(payment.Value);
            lines.Add(Line("created", null));
        }

        var errors = lines.Count(x => x.Action == "error");
        if (!command.DryRun && errors == 0 && payments.Count > 0)
        {
            foreach (var month in payments.Select(x => x.Month).Distinct())
                (await PayrollMonths.TrackAsync(db, month, cancellationToken)).RecordChange(Transfer, now);
            db.PayrollPayments.AddRange(payments);
            await db.SaveChangesAsync(cancellationToken);
        }

        return Result.Success(new PayrollPaymentImportResult(command.DryRun || errors > 0,
            lines.Count(x => x.Action == "created"), lines.Count(x => x.Action == "unchanged"), errors, lines));
    }
}
