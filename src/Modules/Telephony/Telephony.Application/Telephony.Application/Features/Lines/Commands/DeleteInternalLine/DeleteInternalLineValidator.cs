namespace Telephony.Application.Features.Lines.Commands.DeleteInternalLine;

public sealed class DeleteInternalLineValidator : AbstractValidator<DeleteInternalLineCommand>
{
    public DeleteInternalLineValidator()
    {
        RuleFor(x => x.Id).NotEqual(Guid.Empty).WithMessage("Невідомий внутрішній номер.");
    }
}
