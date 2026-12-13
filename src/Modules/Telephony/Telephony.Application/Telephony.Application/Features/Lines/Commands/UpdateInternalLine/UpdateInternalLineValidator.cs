namespace Telephony.Application.Features.Lines.Commands.UpdateInternalLine;

public sealed class UpdateInternalLineValidator : AbstractValidator<UpdateInternalLineCommand>
{
    public UpdateInternalLineValidator()
    {
        RuleFor(x => x.Id).NotEqual(Guid.Empty).WithMessage("Невідомий внутрішній номер.");
        RuleFor(x => x.StaffUserId).GreaterThan(0).WithMessage(InternalLineErrors.StaffRequired.Message);
    }
}
