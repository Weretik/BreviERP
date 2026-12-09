namespace Deals.Application.Features.Deals.Queries.GetDeal;

/// <summary>A deal of «Угоди» with every field and its lines; read-only in Brevi for now.</summary>
/// <param name="CustomerId">Public id of the client in «Клієнти»; null when KeepinCRM's client is not in Brevi.</param>
/// <param name="KeepinCrmUpdatedAt">When KeepinCRM last changed the deal, as of the last import.</param>
/// <param name="UpdatedAt">When an import last changed the deal in Brevi.</param>
public sealed record DealDetailDto(
    Guid Id,
    string Title,
    Guid? CustomerId,
    string? CustomerName,
    string? ResponsibleName,
    string? FunnelName,
    string? StageName,
    decimal Total,
    string Currency,
    string? Comment,
    string? Result,
    DateTimeOffset OpenedAt,
    DateTimeOffset? ClosedAt,
    long? KeepinCrmAgreementId,
    DateTimeOffset? KeepinCrmUpdatedAt,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    IReadOnlyList<DealLineDto> Lines);
