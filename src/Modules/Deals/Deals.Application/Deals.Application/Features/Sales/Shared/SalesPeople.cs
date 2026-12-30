using Deals.Application.Abstractions.Identity;
using Deals.Application.Features.Deals.Shared;

namespace Deals.Application.Features.Sales.Shared;

/// <summary>
/// Whose sale a deal is (DEAL-004 R-06): the saved employee, or the one a KeepinCRM name stands for
/// (<see cref="DealResponsibleNameMatcher"/>).
/// </summary>
internal sealed class SalesPeople(IReadOnlyList<DealStaffMember> staff)
{
    public const string NobodyName = "Без відповідального";

    private readonly DealResponsibleNameMatcher _matcher = new(staff);
    private readonly Dictionary<int, string> _names = staff.ToDictionary(x => x.Id, x => x.Name);

    public IEnumerable<DealStaffMember> Managers => staff.Where(x => x.IsManager);

    public int? UserIdOf(DealSaleRow deal) => (deal.ResponsibleUserId ?? _matcher.Find(deal.ResponsibleName))?.Value;

    /// <summary>The employee's present name, else the one saved with the deal.</summary>
    public string NameOf(DealSaleRow deal) => UserIdOf(deal) is { } id
        ? _names.GetValueOrDefault(id) ?? deal.ResponsibleName ?? $"Користувач #{id}"
        : NobodyName;
}
