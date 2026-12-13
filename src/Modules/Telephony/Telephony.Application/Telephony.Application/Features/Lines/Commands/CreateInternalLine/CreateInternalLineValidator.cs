namespace Telephony.Application.Features.Lines.Commands.CreateInternalLine;

public sealed class CreateInternalLineValidator : AbstractValidator<CreateInternalLineCommand>
{
    public CreateInternalLineValidator()
    {
        RuleFor(x => x.Number).NotEmpty().MaximumLength(InternalNumber.MaxLength).Matches("^[0-9]+$")
            .WithMessage(InternalLineErrors.NumberInvalid.Message);
        RuleFor(x => x.StaffUserId).GreaterThan(0).WithMessage(InternalLineErrors.StaffRequired.Message);
    }
}
