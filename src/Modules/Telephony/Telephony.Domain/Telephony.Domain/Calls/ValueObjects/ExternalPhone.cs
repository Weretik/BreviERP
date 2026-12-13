namespace Telephony.Domain.Calls.ValueObjects;

/// <summary>
/// The outside number of a call as Binotel sent it, with its match key: the last 9 digits (the Ukrainian subscriber
/// number without 0, 380 or +380), or every digit of a shorter number. A client card finds its calls by the keys of its
/// contact phones (TEL-001 D2, R-01).
/// </summary>
public readonly record struct ExternalPhone
{
    public const int MaxLength = 30;
    public const int KeyLength = 9;
    public const int MinDigits = 3;

    private ExternalPhone(string number, string key)
    {
        Number = number;
        Key = key;
    }

    public string Number { get; }
    public string Key { get; }

    public static DomainResult<ExternalPhone> Create(string? number)
    {
        var text = number?.Trim() ?? string.Empty;
        if (text.Length > MaxLength) return CallErrors.ExternalNumberTooLong;
        var key = KeyOf(text);
        return key.Length < MinDigits ? CallErrors.ExternalNumberInvalid : new ExternalPhone(text, key);
    }

    /// <summary>The match key of any phone text: its last 9 digits, or all of them when there are fewer.</summary>
    public static string KeyOf(string? phone)
    {
        var digits = new string((phone ?? string.Empty).Where(char.IsAsciiDigit).ToArray());
        return digits.Length > KeyLength ? digits[^KeyLength..] : digits;
    }
}
