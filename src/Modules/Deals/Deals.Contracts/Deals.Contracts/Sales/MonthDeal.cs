namespace Deals.Contracts.Sales;

/// <summary>A deal opened in a month.</summary>
/// <param name="Exclusion">Why the deal is not a sale; null when it is one.</param>
public sealed record MonthDeal(
    Guid Id,
    string Title,
    string? CustomerName,
    int? ResponsibleUserId,
    string? ResponsibleName,
    DateOnly OpenedOn,
    DateOnly? PrepaidOn,
    decimal Total,
    decimal RetroBonus,
    string Currency,
    MonthDealExclusion? Exclusion);
