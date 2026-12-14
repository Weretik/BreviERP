using BuildingBlocks.Domain.Identifiers.People;
using Deals.Application.Abstractions.Identity;

namespace Deals.Application.Features.Deals.Commands.Shared;

/// <summary>
/// The choices of the deal form that live outside the deal (DEAL-003): the stage must be one of «Етапи угод» (D2) and
/// the responsible an active employee (D3). <paramref name="deal"/> is the deal being edited, null for a new one.
/// </summary>
public sealed class DealChoices(IDealsDbContext db, IDealStaffLookup staff)
{
    public async Task<DomainResult> CheckStageAsync(string? stage, Deal? deal, CancellationToken cancellationToken)
    {
        if (Deal.Clean(stage) is null || Deal.Clean(stage) == deal?.StageName) return DomainResult.Success();
        var list = await db.DealStages.AsNoTracking().Select(x => x.Name).ToListAsync(cancellationToken);
        return DomainResult.Ensure(DealStage.Allows(stage, list, deal?.StageName), () => DealErrors.StageNotInList);
    }

    /// <summary>
    /// The same employee keeps the saved name; none keeps an imported name that was never linked and clears a linked
    /// one; a newly chosen employee must be active.
    /// </summary>
    public async Task<DomainResult<DealResponsible>> ResponsibleAsync(int? userId, Deal? deal,
        CancellationToken cancellationToken)
    {
        if (userId is null)
            return deal is { ResponsibleUserId: null }
                ? DealResponsible.Create(null, deal.ResponsibleName)
                : DealResponsible.None;
        if (deal?.ResponsibleUserId?.Value == userId)
            return DealResponsible.Create(deal.ResponsibleUserId, deal.ResponsibleName);

        var member = await staff.FindActiveAsync(userId.Value, cancellationToken);
        if (member is null) return DealErrors.ResponsibleNotFound;
        var name = member.Name.Length <= Deal.NameMaxLength ? member.Name : member.Name[..Deal.NameMaxLength];
        return DealResponsible.Create(new UserId(member.Id), name);
    }
}
