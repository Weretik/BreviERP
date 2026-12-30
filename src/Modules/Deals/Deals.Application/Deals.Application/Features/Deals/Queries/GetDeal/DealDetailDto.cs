namespace Deals.Application.Features.Deals.Queries.GetDeal;

/// <summary>A deal of «Угоди» with every field and its lines.</summary>
/// <param name="CustomerId">Public id of the client in «Клієнти»; null when KeepinCRM's client is not in Brevi.</param>
/// <param name="KeepinCrmUpdatedAt">When KeepinCRM last changed the deal, as of the last import.</param>
/// <param name="UpdatedAt">When the deal last changed in Brevi (an edit or an import).</param>
/// <param name="ResponsibleUserId">The Brevi employee responsible; null for a KeepinCRM name that matched no one.</param>
/// <param name="RetroBonus">Retro bonus in the deal's currency (DEAL-003 D1).</param>
/// <param name="SalaryBase">The sum the manager's salary is counted from: <paramref name="Total"/> without the retro bonus.</param>
/// <param name="PrepaidOn">«Дата передоплати» (DEAL-004); null when no prepayment is marked, so the deal is not a sale yet.</param>
/// <param name="Version">Send it back with «Редагувати»; a stale one answers 409 (DEAL-002 R-03).</param>
/// <param name="ChangedInBrevi">An imported deal changed in Brevi: KeepinCRM no longer refreshes it (DEAL-002 D4).</param>
/// <param name="LegalEntityName">The client's legal entity the deal is with, as saved with the deal; null when not chosen (CP-004).</param>
public sealed record DealDetailDto(
    Guid Id,
    string Title,
    Guid? CustomerId,
    string? CustomerName,
    Guid? LegalEntityId,
    string? LegalEntityName,
    string? LegalEntityTaxCode,
    int? ResponsibleUserId,
    string? ResponsibleName,
    string? FunnelName,
    string? StageName,
    decimal Total,
    string Currency,
    decimal RetroBonus,
    decimal SalaryBase,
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
    IReadOnlyList<DealLineDto> Lines,
    DateOnly? PrepaidOn = null);
