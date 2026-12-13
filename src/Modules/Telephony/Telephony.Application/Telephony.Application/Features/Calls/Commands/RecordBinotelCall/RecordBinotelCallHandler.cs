using BuildingBlocks.Application.Idempotency;
using Telephony.Application.Features.Calls.Shared;

namespace Telephony.Application.Features.Calls.Commands.RecordBinotelCall;

/// <summary>
/// Upserts one call by its Binotel id (TEL-001 R-02, R-03). Binotel retries the webhook up to 7 times and the task may
/// read the same call: a repeat writes nothing, and a racing insert of the same id is answered as already saved.
/// </summary>
public sealed class RecordBinotelCallHandler(ICallRepository calls, ITelephonyDbContext db, TimeProvider time)
    : ICommandHandler<RecordBinotelCallCommand, Result<RecordBinotelCallResponse>>
{
    public async ValueTask<Result<RecordBinotelCallResponse>> Handle(RecordBinotelCallCommand command,
        CancellationToken cancellationToken)
    {
        var upsert = await CallUpsert.ApplyAsync([command.Call], calls, time.GetUtcNow(), cancellationToken);
        if (upsert.Skipped.Count > 0)
            return Result.Invalid(new ValidationError("callDetails", upsert.Skipped[0], "Telephony.Call.Invalid",
                ValidationSeverity.Error));
        if (upsert.Added + upsert.Updated == 0) return Result.Success(new RecordBinotelCallResponse(false));

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.IsRace())
        {
            return Result.Success(new RecordBinotelCallResponse(false));
        }

        return Result.Success(new RecordBinotelCallResponse(upsert.Added > 0));
    }
}
