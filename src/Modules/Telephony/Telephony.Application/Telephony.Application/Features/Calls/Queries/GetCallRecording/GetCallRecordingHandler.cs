using Telephony.Application.Abstractions.Binotel;

namespace Telephony.Application.Features.Calls.Queries.GetCallRecording;

/// <summary>
/// Unknown call → 404; a call without a recording (R-01) → 409 before Binotel is asked; Binotel not set up or failing →
/// 503 with the reason; Binotel without a link → 409 (TEL-001 R-08).
/// </summary>
public sealed class GetCallRecordingHandler(ITelephonyDbContext db, IBinotelSettings settings, IBinotelApi binotel)
    : IQueryHandler<GetCallRecordingQuery, Result<CallRecordingDto>>
{
    public const string NotConnected = "Binotel не підключено: немає ключа і секрету API. Запис послухати не можна.";
    public const string NoLink = "Binotel не має запису цього дзвінка.";

    public async ValueTask<Result<CallRecordingDto>> Handle(GetCallRecordingQuery query,
        CancellationToken cancellationToken)
    {
        var id = new CallId(query.CallId);
        var call = await db.Calls.AsNoTracking().Where(x => x.Id == id)
            .Select(x => new { x.BinotelCallId, x.Outcome, x.TalkSeconds })
            .SingleOrDefaultAsync(cancellationToken);
        if (call is null) return CallErrors.NotFound.ToResult<CallRecordingDto>();
        if (!Call.HasRecordingOf(call.Outcome, call.TalkSeconds)) return CallErrors.NoRecording.ToResult<CallRecordingDto>();
        if (!settings.ApiConfigured) return Result.Unavailable(NotConnected);

        var read = await binotel.GetRecordingAsync(call.BinotelCallId, cancellationToken);
        if (!read.IsAvailable) return Result.Unavailable(read.Failure!);
        return read.Url is { } url ? Result.Success(new CallRecordingDto(url)) : Result.Conflict(NoLink);
    }
}
