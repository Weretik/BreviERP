using BuildingBlocks.Application.Idempotency;
using BuildingBlocks.Domain.Identifiers.People;
using Telephony.Application.Abstractions.People;

namespace Telephony.Application.Features.Lines.Commands.UpdateInternalLine;

public sealed class UpdateInternalLineHandler(
    IInternalLineRepository lines,
    ITelephonyStaff staff,
    ITelephonyDbContext db,
    TimeProvider time) : ICommandHandler<UpdateInternalLineCommand, Result>
{
    public const string Concurrent = "Цей номер щойно змінив хтось інший. Оновіть сторінку.";

    public async ValueTask<Result> Handle(UpdateInternalLineCommand command, CancellationToken cancellationToken)
    {
        var line = await lines.FindAsync(new InternalLineId(command.Id), cancellationToken);
        if (line is null) return InternalLineErrors.NotFound.ToResult();
        var member = await staff.FindActiveAsync(command.StaffUserId, cancellationToken);
        if (member is null) return InternalLineErrors.StaffNotFound.ToResult();

        var changed = line.Reassign(new UserId(member.Id), member.Name, time.GetUtcNow());
        if (changed.IsFailure) return changed.Error!.ToResult();
        if (!changed.Value) return Result.Success();
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.IsRace())
        {
            return Result.Conflict(Concurrent);
        }

        return Result.Success();
    }
}
