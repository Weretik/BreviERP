using System.Text.RegularExpressions;

namespace Catalog.Application.Features.Product.Commands.AutoLinkSewingPassports;

/// <summary>
/// Reads the site article numbers (sale SKUs of a model's fabric variants) from a passport file name such as
/// «ПУЛЬС 969–970 — паспорт моделі.pdf»: every run of 3 to 6 digits, so ranges with «-», «–» or «—» give both ends
/// (CAT-020 D-07).
/// </summary>
public static partial class PassportFileName
{
    public static IReadOnlyList<string> ArticleNumbers(string? fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName)) return [];
        var name = fileName[(fileName.LastIndexOfAny(['/', '\\']) + 1)..];
        if (name.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase)) name = name[..^4];
        return Numbers().Matches(name).Select(x => x.Value).Distinct().ToList();
    }

    [GeneratedRegex(@"(?<!\d)\d{3,6}(?!\d)", RegexOptions.CultureInvariant)]
    private static partial Regex Numbers();
}
