namespace Deals.Application.Features.Deals.Commands.Shared;

/// <summary>
/// What «Нова угода» and «Редагувати» send (DEAL-002): the fields of an imported deal (D1). <paramref name="Total"/> counts
/// only for a deal without lines; with lines the sum is theirs (D3). No <paramref name="OpenedAt"/> means now (new) or
/// the saved date (edit).
/// </summary>
public sealed record DealInput(
    string Title,
    Guid? CustomerId,
    string? ResponsibleName,
    string? FunnelName,
    string? StageName,
    decimal Total,
    string? Currency,
    string? Comment,
    string? Result,
    DateTimeOffset? OpenedAt,
    DateTimeOffset? ClosedAt,
    IReadOnlyList<DealLineInput> Lines);

/// <summary>A line typed in Brevi: its sum is quantity × price.</summary>
public sealed record DealLineInput(string Title, string? Sku, decimal Quantity, decimal Price);
