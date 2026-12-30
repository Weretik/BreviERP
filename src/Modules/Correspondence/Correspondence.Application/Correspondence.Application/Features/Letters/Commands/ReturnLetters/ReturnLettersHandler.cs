using BuildingBlocks.Application.Idempotency;
using Correspondence.Application.Features.Letters.Shared;

namespace Correspondence.Application.Features.Letters.Commands.ReturnLetters;

/// <summary>A repeat writes nothing.</summary>
public sealed class ReturnLettersHandler(ILetterRepository letters, ICorrespondenceDbContext db, TimeProvider time)
    : ICommandHandler<ReturnLettersCommand, Result>
{
    public async ValueTask<Result> Handle(ReturnLettersCommand command, CancellationToken cancellationToken)
    {
        var owner = new UserId(command.OwnerId);
        var ids = command.Ids.Distinct().Select(x => new LetterId(x)).ToArray();
        var own = await letters.ListOwnAsync(owner, ids, cancellationToken);
        if (own.Count != ids.Length) return LetterErrors.NotFound.ToResult();

        var now = time.GetUtcNow();
        foreach (var letter in own) letter.Return(owner, now);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.IsRace())
        {
            return Result.Conflict(LetterMessages.Concurrent);
        }

        return Result.NoContent();
    }
}
