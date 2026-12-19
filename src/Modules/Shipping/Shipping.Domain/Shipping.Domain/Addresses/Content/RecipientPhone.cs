namespace Shipping.Domain.Addresses.Content;

/// <summary>
/// A Ukrainian mobile or city number of the recipient (SHP-001 R-01), kept as 12 digits <c>380XXXXXXXXX</c>. Input may
/// carry spaces, brackets, dashes or a plus: «067 123-45-67», «+380671234567» and «380671234567» are the same phone.
/// </summary>
public readonly record struct RecipientPhone
{
    public const int Length = 12;

    private RecipientPhone(string value) => Value = value;

    public string Value { get; }

    public static DomainResult<RecipientPhone> Create(string? value)
    {
        var digits = new string((value ?? string.Empty).Where(char.IsAsciiDigit).ToArray());
        if (digits.Length == 10 && digits[0] == '0') digits = "38" + digits;
        return digits.Length == Length && digits.StartsWith("380", StringComparison.Ordinal)
            ? new RecipientPhone(digits)
            : AddressBookErrors.PhoneInvalid;
    }

    public override string ToString() => Value;
}
