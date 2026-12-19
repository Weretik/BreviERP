using Counterparties.Domain.Customers.Notes;

namespace Counterparties.Application.Features.Customers.Commands.AddCustomerNote;

public sealed class AddCustomerNoteValidator : AbstractValidator<AddCustomerNoteCommand>
{
    public AddCustomerNoteValidator()
    {
        RuleFor(x => x.RequestId).NotEmpty().WithMessage("Неправильний запит. Оновіть сторінку й спробуйте ще раз.");
        RuleFor(x => x.Actor.UserId).GreaterThan(0);
        RuleFor(x => x.CustomerId).NotEmpty().WithMessage("Оберіть клієнта.");
        RuleFor(x => x.Text).Must(x => !string.IsNullOrWhiteSpace(x)).WithMessage("Напишіть текст нотатки.")
            .MaximumLength(CustomerNote.TextMaxLength)
            .WithMessage($"Нотатка — не більше {CustomerNote.TextMaxLength} символів.");
    }
}
