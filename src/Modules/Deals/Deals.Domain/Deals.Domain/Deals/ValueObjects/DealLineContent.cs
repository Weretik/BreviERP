namespace Deals.Domain.Deals.ValueObjects;

/// <summary>One line of a deal as the source gives it: what, code (SKU as text), how many, price and line sum.</summary>
public readonly record struct DealLineContent
{
    private DealLineContent(string title, string? sku, decimal quantity, decimal price, decimal total)
    {
        Title = title;
        Sku = sku;
        Quantity = quantity;
        Price = price;
        Total = total;
    }

    public string Title { get; }
    public string? Sku { get; }
    public decimal Quantity { get; }
    public decimal Price { get; }
    public decimal Total { get; }

    /// <summary>A line typed in Brevi (DEAL-002 D3): the price is not negative and the sum is quantity × price.</summary>
    public static DomainResult<DealLineContent> Priced(string? title, string? sku, decimal quantity, decimal price)
    {
        if (price < 0) return DealErrors.LinePriceNegative;
        var rounded = decimal.Round(price, 2, MidpointRounding.AwayFromZero);
        return Create(title, sku, quantity, rounded, quantity * rounded);
    }

    public static DomainResult<DealLineContent> Create(string? title, string? sku, decimal quantity, decimal price,
        decimal total)
    {
        var name = Deal.Clean(title);
        if (name is null) return DealErrors.LineTitleRequired;
        if (name.Length > DealLine.TitleMaxLength) return DealErrors.LineTitleTooLong;
        if (quantity < 0) return DealErrors.LineQuantityNegative;
        var code = Deal.Clean(sku);
        return new DealLineContent(name, code?.Length > DealLine.SkuMaxLength ? code[..DealLine.SkuMaxLength] : code,
            decimal.Round(quantity, 3, MidpointRounding.AwayFromZero), decimal.Round(price, 2, MidpointRounding.AwayFromZero),
            decimal.Round(total, 2, MidpointRounding.AwayFromZero));
    }
}
