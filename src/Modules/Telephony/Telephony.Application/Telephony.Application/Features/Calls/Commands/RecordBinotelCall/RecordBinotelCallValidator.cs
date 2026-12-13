namespace Telephony.Application.Features.Calls.Commands.RecordBinotelCall;

public sealed class RecordBinotelCallValidator : AbstractValidator<RecordBinotelCallCommand>
{
    public RecordBinotelCallValidator()
    {
        RuleFor(x => x.Call.BinotelCallId).GreaterThan(0).WithMessage(CallErrors.BinotelIdInvalid.Message);
        RuleFor(x => x.Call.StartedAt).NotEqual(default(DateTimeOffset)).WithMessage(CallErrors.StartRequired.Message);
        RuleFor(x => x.Call.Direction).IsInEnum().WithMessage(CallErrors.DirectionInvalid.Message);
    }
}
