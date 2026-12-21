using System.Text.RegularExpressions;
using BuildingBlocks.Domain.Results;

namespace Counterparties.Domain.Customers.Profile;

/// <summary>
/// «Кількість працівників» (CP-002 R-09): a number or a range as written, such as «25» or «40–100» from KeepinCRM. A range is
/// never turned into one number; it only has to hold a number and, when it is «від–до», not go down.
/// </summary>
public readonly partial record struct EmployeeCount
{
    public const int MaxLength = 50;

    private EmployeeCount(string value) => Value = value;

    public string Value { get; }

    /// <summary>The trimmed text with single spaces; null when empty.</summary>
    public static DomainResult<EmployeeCount?> Create(string? text)
    {
        var value = text is null ? "" : Spaces().Replace(text.Trim(), " ");
        if (value.Length == 0) return DomainResult<EmployeeCount?>.Success(null);
        if (value.Length > MaxLength) return CustomerErrors.TooLong("employeeCount", MaxLength);
        if (!value.Any(char.IsDigit)) return CustomerErrors.EmployeeCountInvalid();
        if (Range().Match(value) is { Success: true } range
            && long.TryParse(range.Groups["from"].Value, out var from) && long.TryParse(range.Groups["to"].Value, out var to)
            && from > to)
            return CustomerErrors.EmployeeCountInvalid();
        return new EmployeeCount(value);
    }

    /// <summary>A value the database kept; it was checked by <see cref="Create"/> when it was saved.</summary>
    public static EmployeeCount FromStored(string value) => new(value);

    public override string ToString() => Value;

    [GeneratedRegex(@"\s+")]
    private static partial Regex Spaces();

    [GeneratedRegex(@"^(?<from>\d{1,9})\s*[-–—]\s*(?<to>\d{1,9})$")]
    private static partial Regex Range();
}
