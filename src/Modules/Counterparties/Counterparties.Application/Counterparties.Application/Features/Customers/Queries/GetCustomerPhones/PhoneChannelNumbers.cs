namespace Counterparties.Application.Features.Customers.Queries.GetCustomerPhones;

/// <summary>The numbers of one typed phone channel, digits only.</summary>
public static class PhoneChannelNumbers
{
    private static readonly char[] Separators = [',', ';', '/', '\\', '|', '\n', '\r'];

    private const int MinDigits = 5;

    /// <summary>
    /// Each part between separators with at least five digits, as digits; a part that holds two whole Ukrainian numbers
    /// without a separator (20 digits: 0XXXXXXXXX twice) is split in the middle.
    /// </summary>
    public static IEnumerable<string> Split(string? value)
    {
        foreach (var part in (value ?? string.Empty).Split(Separators, StringSplitOptions.RemoveEmptyEntries))
        {
            var digits = new string(part.Where(char.IsAsciiDigit).ToArray());
            if (digits.Length < MinDigits) continue;
            if (digits.Length == 20 && digits[0] == '0' && digits[10] == '0')
            {
                yield return digits[..10];
                yield return digits[10..];
                continue;
            }

            yield return digits;
        }
    }
}
