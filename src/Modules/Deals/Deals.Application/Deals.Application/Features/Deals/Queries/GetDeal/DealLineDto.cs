namespace Deals.Application.Features.Deals.Queries.GetDeal;

/// <summary>A line of a deal, in its order.</summary>
public sealed record DealLineDto(int Position, string Title, string? Sku, decimal Quantity, decimal Price, decimal Total);
