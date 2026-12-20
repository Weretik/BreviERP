using Accounting.Domain.Receivables;

namespace Accounting.Application.Features.Receivables.Commands.SetReceivablesStartDate;

public sealed class SetReceivablesStartDateValidator : AbstractValidator<SetReceivablesStartDateCommand>
{
    public SetReceivablesStartDateValidator()
    {
        RuleFor(x => x.Version).GreaterThanOrEqualTo(0).WithMessage("Оновіть сторінку і спробуйте ще раз.");
        RuleFor(x => x.By).NotEmpty().MaximumLength(ReceivablesPolicy.ByMaxLength);
    }
}
