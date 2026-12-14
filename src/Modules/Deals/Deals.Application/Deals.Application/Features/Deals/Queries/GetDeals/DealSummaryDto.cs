namespace Deals.Application.Features.Deals.Queries.GetDeals;

/// <summary>A row of «Угоди».</summary>
/// <param name="CustomerId">Public id of the client in «Клієнти»; null when KeepinCRM's client is not in Brevi.</param>
/// <param name="CustomerName">The client's name as saved with the deal.</param>
/// <param name="SalaryBase">The sum without the retro bonus, which the manager's salary is counted from (DEAL-003 D1).</param>
/// <param name="Result">How the deal ended, as KeepinCRM says it; null while open.</param>
public sealed record DealSummaryDto(
    Guid Id,
    string Title,
    Guid? CustomerId,
    string? CustomerName,
    int? ResponsibleUserId,
    string? ResponsibleName,
    string? FunnelName,
    string? StageName,
    decimal Total,
    string Currency,
    decimal RetroBonus,
    decimal SalaryBase,
    string? Result,
    DateTimeOffset OpenedAt,
    DateTimeOffset? ClosedAt,
    long? KeepinCrmAgreementId);
