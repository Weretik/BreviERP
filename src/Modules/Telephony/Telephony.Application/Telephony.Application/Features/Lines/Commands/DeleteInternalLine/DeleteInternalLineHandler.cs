namespace Telephony.Application.Features.Lines.Commands.DeleteInternalLine;

public sealed class DeleteInternalLineHandler(IInternalLineRepository lines, ITelephonyDbContext db)
    : ICommandHandler<DeleteInternalLineCommand, Result>
{
    public async ValueTask<Result> Handle(DeleteInternalLineCommand command, CancellationToken cancellationToken)
    {
        var line = await lines.FindAsync(new InternalLineId(command.Id), cancellationToken);
        if (line is null) return InternalLineErrors.NotFound.ToResult();
        lines.Remove(line);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            // Someone else deleted it first: the result is the same.
        }

        return Result.Success();
    }
}
