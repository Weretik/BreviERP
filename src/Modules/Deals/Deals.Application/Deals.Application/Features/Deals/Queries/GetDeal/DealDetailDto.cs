namespace Deals.Application.Features.Deals.Queries.GetDeal;

/// <summary>A deal of «Угоди» with every field and its lines.</summary>
/// <param name="CustomerId">Public id of the client in «Клієнти»; null when KeepinCRM's client is not in Brevi.</param>
/// <param name="KeepinCrmUpdatedAt">When KeepinCRM last changed the deal, as of the last import.</param>
/// <param name="UpdatedAt">When the deal last changed in Brevi (an edit or an import).</param>
/// <param name="Version">Send it back with «Редагувати»; a stale one answers 409 (DEAL-002 R-03).</param>
/// <param name="ChangedInBrevi">An imported deal changed in Brevi: KeepinCRM no longer refreshes it (DEAL-002 D4).</param>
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
    int Version,
    bool ChangedInBrevi,
    IReadOnlyList<DealLineDto> Lines);
