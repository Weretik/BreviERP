namespace Deals.Application.Features.Deals.Queries.GetDealOptions;

/// <summary>The names already used in deals, for the form's suggestions and the stage filter (DEAL-002 R-06).</summary>
public sealed record GetDealOptionsQuery : IQuery<Result<DealOptionsDto>>
{
    public const int MaxNames = 200;
}

/// <summary>Distinct names in use, each sorted, at most <see cref="GetDealOptionsQuery.MaxNames"/>.</summary>
public sealed record DealOptionsDto(
    IReadOnlyList<string> ResponsibleNames,
    IReadOnlyList<string> FunnelNames,
    IReadOnlyList<string> StageNames);
