using Production.Domain.Orders;
using Production.Domain.Payroll;
using Production.Application.Features.Orders.Shared.Validation;

namespace Production.Application.Features.Payroll.Commands.ImportPayrollPayments;

public sealed class ImportPayrollPaymentsValidator : AbstractValidator<ImportPayrollPaymentsCommand>
{
    public const int LegacyIdMaxLength = 100;

    public ImportPayrollPaymentsValidator()
    {
        RuleFor(x => x.Actor).ValidActor();
        RuleFor(x => x.Rows).NotNull().Must(x => x.Count is > 0 and <= 5000)
            .WithMessage("У файлі має бути від 1 до 5000 виплат.");
        RuleForEach(x => x.Rows).ChildRules(row =>
        {
            row.RuleFor(x => x.LegacyId).NotEmpty().MaximumLength(LegacyIdMaxLength);
            row.RuleFor(x => x.EmployeeName).NotEmpty().MaximumLength(ProductionOrder.PersonMaxLength);
            row.RuleFor(x => x.Month).Must(x => x is null || Shared.PayrollMonths.TryParse(x, out _))
                .WithMessage("Місяць — у вигляді РРРР-ММ.");
            row.RuleFor(x => x.Kind).Must(x => x is null || (Enum.TryParse<PayrollPaymentKind>(x, out var k) && Enum.IsDefined(k)))
                .WithMessage("Невідомий вид виплати.");
            row.RuleFor(x => x.Amount).GreaterThan(0).LessThanOrEqualTo(PayrollPayment.MaxAmount)
                .WithMessage("Сума — більше нуля.");
            row.RuleFor(x => x.Comment).MaximumLength(PayrollPayment.CommentMaxLength);
            row.RuleFor(x => x.VoidReason).MaximumLength(PayrollPayment.ReasonMaxLength);
        }).When(x => x.Rows is not null);
    }
}
