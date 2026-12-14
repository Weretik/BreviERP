namespace Deals.Application.Features.Deals.Queries.GetDealOptions;

/// <summary>
/// What the deal form and the stage filter offer (DEAL-003 R-05): the employees a deal may be given to, the funnels in
/// use and «Етапи угод» in order.
/// </summary>
public sealed record GetDealOptionsQuery : IQuery<Result<DealOptionsDto>>
{
    public const int MaxNames = 200;
}

/// <summary>Employees by name, funnels in use (sorted, at most <see cref="GetDealOptionsQuery.MaxNames"/>), the stage list.</summary>
public sealed record DealOptionsDto(
    IReadOnlyList<DealResponsibleOptionDto> Responsibles,
    IReadOnlyList<string> FunnelNames,
    IReadOnlyList<string> StageNames);

/// <summary>An employee of the «Відповідальний» list.</summary>
public sealed record DealResponsibleOptionDto(int Id, string Name);
