using BuildingBlocks.Application.Idempotency;

namespace Correspondence.Application.Features.Mailboxes.Commands.DisconnectMailbox;

/// <summary>A repeat changes nothing. The background step that runs at the same moment repeats itself.</summary>
public sealed class DisconnectMailboxHandler(IMailboxRepository mailboxes, ICorrespondenceDbContext db)
    : ICommandHandler<DisconnectMailboxCommand, Result>
{
    public const string Concurrent = "Пошта саме читається. Спробуйте ще раз за хвилину.";

    public async ValueTask<Result> Handle(DisconnectMailboxCommand command, CancellationToken cancellationToken)
    {
        var mailbox = await mailboxes.FindConnectedAsync(new UserId(command.UserId), cancellationToken);
        if (mailbox is null || !mailbox.Disconnect()) return Result.NoContent();
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.IsRace())
        {
            return Result.Conflict(Concurrent);
        }

        return Result.NoContent();
    }
}
