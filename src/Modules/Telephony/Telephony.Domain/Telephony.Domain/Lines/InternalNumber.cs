namespace Telephony.Domain.Lines;

/// <summary>An internal number (line) of Binotel: 1 to 10 digits, such as 901 (TEL-001 R-09).</summary>
public readonly record struct InternalNumber
{
    public const int MaxLength = 10;

    private InternalNumber(string value) => Value = value;

    public string Value { get; }

    public static DomainResult<InternalNumber> Create(string? value)
    {
        var text = value?.Trim() ?? string.Empty;
        return text.Length is >= 1 and <= MaxLength && text.All(char.IsAsciiDigit)
            ? new InternalNumber(text)
            : InternalLineErrors.NumberInvalid;
    }

    public override string ToString() => Value;
}
