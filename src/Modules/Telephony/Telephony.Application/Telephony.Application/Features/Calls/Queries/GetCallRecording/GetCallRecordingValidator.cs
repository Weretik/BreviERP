namespace Telephony.Application.Features.Calls.Queries.GetCallRecording;

public sealed class GetCallRecordingValidator : AbstractValidator<GetCallRecordingQuery>
{
    public GetCallRecordingValidator()
    {
        RuleFor(x => x.CallId).NotEqual(Guid.Empty).WithMessage("Невідомий дзвінок.");
    }
}
