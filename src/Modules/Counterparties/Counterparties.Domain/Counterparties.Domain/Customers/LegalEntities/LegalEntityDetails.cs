using System.Text.RegularExpressions;
using BuildingBlocks.Domain.Results;

namespace Counterparties.Domain.Customers.LegalEntities;

/// <summary>What a legal entity is on paper: official name, ЄДРПОУ / ІПН, IBAN and address (CP-004 R-01).</summary>
public readonly partial record struct LegalEntityDetails
{
    public const int NameMaxLength = 500;
    public const int TaxCodeMaxLength = 80;
    public const int IbanMaxLength = 34;
    public const int AddressMaxLength = 500;

    private LegalEntityDetails(string name, string? taxCode, string? iban, string? address)
    {
        Name = name;
        TaxCode = taxCode;
        Iban = iban;
        Address = address;
    }

    public string Name { get; }
    public string? TaxCode { get; }
    public string? Iban { get; }
    public string? Address { get; }

    /// <param name="current">The saved details: a code or IBAN written before CP-004 stays valid while it is not changed.</param>
    public static DomainResult<LegalEntityDetails> Create(string? name, string? taxCode, string? iban, string? address,
        LegalEntityDetails? current = null)
    {
        var cleanName = CustomerText.Required(name, NameMaxLength, "name");
        if (cleanName.IsFailure) return cleanName.Error!;
        var cleanAddress = CustomerText.Optional(address, AddressMaxLength, "address");
        if (cleanAddress.IsFailure) return cleanAddress.Error!;
        var code = Kept(taxCode, current?.TaxCode) ?? Compact(taxCode, dashes: true);
        if (code is not null && code != current?.TaxCode && !TaxCodePattern().IsMatch(code))
            return LegalEntityErrors.TaxCodeInvalid();
        var account = Compact(iban, dashes: false)?.ToUpperInvariant();
        if (account is not null && account != current?.Iban && !IbanPattern().IsMatch(account))
            return LegalEntityErrors.IbanInvalid();
        return new LegalEntityDetails(cleanName.Value, code, account, cleanAddress.Value);
    }

    /// <summary>The details as they were stored or as the card's own fields say; checked by the card's rules only.</summary>
    internal static LegalEntityDetails FromCard(string name, string? taxCode, string? iban, string? address) =>
        new(name, taxCode, iban, address);

    private static string? Kept(string? value, string? current) =>
        current is not null && value?.Trim() == current ? current : null;

    private static string? Compact(string? value, bool dashes)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        var compact = string.Concat(value.Where(x => !char.IsWhiteSpace(x) && !(dashes && x == '-')));
        return compact.Length == 0 ? null : compact;
    }

    /// <summary>ЄДРПОУ has 8 digits, a person's ІПН 10, a VAT number 12.</summary>
    [GeneratedRegex(@"^([0-9]{8}|[0-9]{10}|[0-9]{12})\z", RegexOptions.CultureInvariant)]
    private static partial Regex TaxCodePattern();

    [GeneratedRegex(@"^UA[0-9]{27}\z", RegexOptions.CultureInvariant)]
    private static partial Regex IbanPattern();
}
