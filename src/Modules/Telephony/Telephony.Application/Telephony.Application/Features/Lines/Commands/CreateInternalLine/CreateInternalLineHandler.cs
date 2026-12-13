using BuildingBlocks.Application.Idempotency;
using BuildingBlocks.Domain.Identifiers.People;
using Telephony.Application.Abstractions.People;

namespace Telephony.Application.Features.Lines.Commands.CreateInternalLine;

/// <summary>
/// A free number and an active staff member are checked first; the line saves the person's name (D6). A second press
/// with the same number is 409, caught by the unique index too.
/// </summary>
public sealed class CreateInternalLineHandler(
    IInternalLineRepository lines,
    ITelephonyStaff staff,
    ITelephonyDbContext db,
    TimeProvider time) : ICommandHandler<CreateInternalLineCommand, Result<CreateInternalLineResponse>>
{
    public async ValueTask<Result<CreateInternalLineResponse>> Handle(CreateInternalLineCommand command,
        CancellationToken cancellationToken)
    {
        var number = InternalNumber.Create(command.Number);
        if (number.IsFailure) return number.Error!.ToResult<CreateInternalLineResponse>();
        if (await lines.NumberTakenAsync(number.Value.Value, cancellationToken))
            return InternalLineErrors.NumberTaken.ToResult<CreateInternalLineResponse>();
        var member = await staff.FindActiveAsync(command.StaffUserId, cancellationToken);
        if (member is null) return InternalLineErrors.StaffNotFound.ToResult<CreateInternalLineResponse>();

        var created = InternalLine.Create(number.Value.Value, new UserId(member.Id), member.Name, time.GetUtcNow());
        if (created.IsFailure) return created.Error!.ToResult<CreateInternalLineResponse>();
        lines.Add(created.Value);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.IsUniqueViolation())
        {
            return InternalLineErrors.NumberTaken.ToResult<CreateInternalLineResponse>();
        }

        return Result.Success(new CreateInternalLineResponse(created.Value.Id.Value));
    }
}
