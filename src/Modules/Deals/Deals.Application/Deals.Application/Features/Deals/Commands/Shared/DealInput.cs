namespace Deals.Application.Features.Deals.Commands.Shared;

/// <summary>
/// What «Нова угода» and «Редагувати» send (DEAL-002, DEAL-003): the fields of an imported deal plus the retro bonus.
/// <paramref name="Total"/> counts only for a deal without lines; with lines the sum is theirs (DEAL-002 D3). No
/// <paramref name="OpenedAt"/> means now (new) or the saved date (edit). <paramref name="ResponsibleUserId"/> is a Brevi
/// employee (DEAL-003 D3); <paramref name="StageName"/> comes from «Етапи угод» (D2).
/// <paramref name="PrepaidOn"/> is «Дата передоплати» (DEAL-004); marked for the first time without an
/// <paramref name="OpenedAt"/>, it is also the opening day. <paramref name="LegalEntityId"/> is the client's legal entity the deal is with (CP-004 R-05).
/// </summary>
public sealed record DealInput(
    string Title,
    Guid? CustomerId,
    int? ResponsibleUserId,
    string? FunnelName,
    string? StageName,
    decimal Total,
    string? Currency,
    decimal RetroBonus,
    string? Comment,
    string? Result,
    DateTimeOffset? OpenedAt,
    DateTimeOffset? ClosedAt,
    IReadOnlyList<DealLineInput> Lines,
    Guid? LegalEntityId = null,
    DateOnly? PrepaidOn = null);

/// <summary>A line typed in Brevi: its sum is quantity × price.</summary>
public sealed record DealLineInput(string Title, string? Sku, decimal Quantity, decimal Price);
