using Deals.Domain.Deals.ValueObjects;

namespace Deals.Domain.Deals;

/// <summary>A line of a <see cref="Deal"/>; made and replaced only by its deal.</summary>
public sealed class DealLine
{
    public const int TitleMaxLength = 500;
    public const int SkuMaxLength = 100;

    private DealLine()
    {
        Title = string.Empty;
    }

    internal DealLine(DealId dealId, int position, DealLineContent content)
    {
        Id = Guid.CreateVersion7();
        DealId = dealId;
        Position = position;
        Title = content.Title;
        Sku = content.Sku;
        Quantity = content.Quantity;
        Price = content.Price;
        Total = content.Total;
    }

    public Guid Id { get; private set; }
    public DealId DealId { get; private set; }

    /// <summary>Order of the line in the deal, from 1.</summary>
    public int Position { get; private set; }

    public string Title { get; private set; }
    public string? Sku { get; private set; }
    public decimal Quantity { get; private set; }
    public decimal Price { get; private set; }
    public decimal Total { get; private set; }

    internal DealLineContent Content => DealLineContent.Create(Title, Sku, Quantity, Price, Total).Value;
}
