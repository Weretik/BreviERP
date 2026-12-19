using Counterparties.Domain.Customers.Notes;

namespace Counterparties.Application.Features.Customers.Commands.EditCustomerNote;

public sealed class EditCustomerNoteValidator : AbstractValidator<EditCustomerNoteCommand>
{
    public EditCustomerNoteValidator()
    {
        RuleFor(x => x.RequestId).NotEmpty().WithMessage("Неправильний запит. Оновіть сторінку й спробуйте ще раз.");
        RuleFor(x => x.Actor.UserId).GreaterThan(0).WithMessage("Увійдіть знову.");
        RuleFor(x => x.CustomerId).NotEmpty().WithMessage("Оберіть клієнта.");
        RuleFor(x => x.NoteId).NotEmpty().WithMessage("Оберіть нотатку.");
        RuleFor(x => x.Text).Must(x => !string.IsNullOrWhiteSpace(x)).WithMessage("Напишіть текст нотатки.")
            .MaximumLength(CustomerNote.TextMaxLength)
            .WithMessage($"Нотатка — не більше {CustomerNote.TextMaxLength} символів.");
    }
}
