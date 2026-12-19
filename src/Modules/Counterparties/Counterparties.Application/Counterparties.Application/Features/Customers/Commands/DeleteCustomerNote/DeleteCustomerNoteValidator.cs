namespace Counterparties.Application.Features.Customers.Commands.DeleteCustomerNote;

public sealed class DeleteCustomerNoteValidator : AbstractValidator<DeleteCustomerNoteCommand>
{
    public DeleteCustomerNoteValidator()
    {
        RuleFor(x => x.RequestId).NotEmpty().WithMessage("Неправильний запит. Оновіть сторінку й спробуйте ще раз.");
        RuleFor(x => x.Actor.UserId).GreaterThan(0).WithMessage("Увійдіть знову.");
        RuleFor(x => x.CustomerId).NotEmpty().WithMessage("Оберіть клієнта.");
        RuleFor(x => x.NoteId).NotEmpty().WithMessage("Оберіть нотатку.");
    }
}
