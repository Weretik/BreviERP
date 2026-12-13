namespace Telephony.Application.Features.Calls.Commands.SyncBinotelCalls;

public sealed class SyncBinotelCallsValidator : AbstractValidator<SyncBinotelCallsCommand>
{
    public SyncBinotelCallsValidator()
    {
        RuleFor(x => x.MaxWindows).InclusiveBetween(1, SyncBinotelCallsCommand.MaxAllowedWindows)
            .WithMessage($"За один крок можна прочитати від 1 до {SyncBinotelCallsCommand.MaxAllowedWindows} періодів.");
    }
}
