namespace Deals.Domain.Deals.ValueObjects;

/// <summary>The sum of a deal in its currency (ISO code of three Latin letters, UAH when the source sends none).</summary>
public readonly record struct DealTotal
{
    public const string DefaultCurrency = "UAH";

    private DealTotal(decimal amount, string currency)
    {
        Amount = amount;
        Currency = currency;
    }

    public decimal Amount { get; }
    public string Currency { get; }

    public static DomainResult<DealTotal> Create(decimal amount, string? currency)
    {
        var code = string.IsNullOrWhiteSpace(currency) ? DefaultCurrency : currency.Trim().ToUpperInvariant();
        if (code.Length != 3 || !code.All(char.IsAsciiLetterUpper)) return DealErrors.CurrencyInvalid;
        return new DealTotal(decimal.Round(amount, 2, MidpointRounding.AwayFromZero), code);
    }
}
