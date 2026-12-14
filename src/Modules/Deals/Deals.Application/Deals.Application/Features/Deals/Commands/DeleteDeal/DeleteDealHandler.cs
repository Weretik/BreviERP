using BuildingBlocks.Application.Idempotency;

namespace Deals.Application.Features.Deals.Commands.DeleteDeal;

/// <summary>
/// Hides the deal (DEAL-003 R-07): unknown or already deleted → 404, a stale version or a racing save → 409. Records of
/// other modules linked to the deal stay as they are.
/// </summary>
public sealed class DeleteDealHandler(IDealRepository deals, IDealsDbContext db, TimeProvider time)
    : ICommandHandler<DeleteDealCommand, Result>
{
    public async ValueTask<Result> Handle(DeleteDealCommand command, CancellationToken cancellationToken)
    {
        var deal = await deals.GetAsync(new DealId(command.Id), cancellationToken);
        if (deal is null) return DealErrors.NotFound.ToResult();
        if (deal.Version != command.Version) return DealErrors.Stale.ToResult();

        var deleted = deal.Delete(time.GetUtcNow());
        if (deleted.IsFailure) return deleted.Error!.ToResult();
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.IsRace())
        {
            return DealErrors.Stale.ToResult();
        }

        return Result.Success();
    }
}
