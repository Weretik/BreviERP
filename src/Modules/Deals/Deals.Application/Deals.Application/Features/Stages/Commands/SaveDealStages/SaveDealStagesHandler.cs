using BuildingBlocks.Application.Idempotency;

namespace Deals.Application.Features.Stages.Commands.SaveDealStages;

/// <summary>
/// Replaces «Етапи угод» (DEAL-003 R-06): a stage kept by name (case ignored) keeps its row and takes the typed name and
/// place, a new one is added, a missing one is removed; deals are not touched. A repeat writes the same list; two
/// saves at once are caught by the unique name index and the second answers 409.
/// </summary>
public sealed class SaveDealStagesHandler(IDealsDbContext db, TimeProvider time)
    : ICommandHandler<SaveDealStagesCommand, Result<DealStagesDto>>
{
    public const string Concurrent = "Список етапів щойно змінили. Оновіть сторінку.";

    public async ValueTask<Result<DealStagesDto>> Handle(SaveDealStagesCommand command,
        CancellationToken cancellationToken)
    {
        var clean = DealStage.CleanList(command.Names);
        if (clean.IsFailure) return clean.Error!.ToResult<DealStagesDto>();

        var names = clean.Value;
        var saved = await db.DealStages.ToListAsync(cancellationToken);
        var byName = saved.ToDictionary(x => x.Name, StringComparer.OrdinalIgnoreCase);
        var now = time.GetUtcNow();
        for (var i = 0; i < names.Count; i++)
        {
            if (byName.Remove(names[i], out var stage)) stage.Rename(names[i], i + 1);
            else db.DealStages.Add(DealStage.Create(names[i], i + 1, now));
        }

        db.DealStages.RemoveRange(byName.Values);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.IsRace())
        {
            return Result<DealStagesDto>.Conflict(Concurrent);
        }

        return Result.Success(new DealStagesDto(names));
    }
}
