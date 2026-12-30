using BuildingBlocks.Application.Idempotency;
using Correspondence.Application.Features.Letters.Shared;

namespace Correspondence.Application.Features.Letters.Commands.HideLetters;

/// <summary>All or nothing: one attached letter refuses the whole choice. A repeat writes nothing.</summary>
public sealed class HideLettersHandler(ILetterRepository letters, ICorrespondenceDbContext db, TimeProvider time)
    : ICommandHandler<HideLettersCommand, Result>
{
    public async ValueTask<Result> Handle(HideLettersCommand command, CancellationToken cancellationToken)
    {
        var owner = new UserId(command.OwnerId);
        var ids = command.Ids.Distinct().Select(x => new LetterId(x)).ToArray();
        var own = await letters.ListOwnAsync(owner, ids, cancellationToken);
        if (own.Count != ids.Length) return LetterErrors.NotFound.ToResult();

        var now = time.GetUtcNow();
        foreach (var letter in own)
        {
            var hidden = letter.Hide(owner, now);
            if (hidden.IsFailure) return hidden.Error!.ToResult();
        }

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
