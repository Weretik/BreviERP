namespace Counterparties.Domain.Customers.Aliases;

/// <summary>
/// A company name reduced for matching a record that has only the name (CARD-001): quotes, punctuation, case and spaces
/// do not matter, and the legal form (ТОВ, ПП, ФОП …) may stand before or after the name. Two names match when the rest is
/// the same and their legal forms are the same or one of them has none.
/// </summary>
public readonly record struct CompanyNameKey(string Name, string LegalForm)
{
    private const string Separators = "\"'«»„“”‘’`.,()";

    private static readonly HashSet<string> LegalForms = new(StringComparer.Ordinal)
    {
        "тов", "тзов", "тдв", "пп", "пе", "прат", "пат", "ат", "зат", "ват", "фоп", "чп", "дп", "кп", "фг", "сфг", "ооо",
    };

    /// <summary>Null when nothing but a legal form and punctuation is left.</summary>
    public static CompanyNameKey? From(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        var text = new string(value.Select(c => Separators.Contains(c) ? ' ' : char.ToLowerInvariant(c)).ToArray());
        var words = text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        var name = string.Join(' ', words.Where(x => !LegalForms.Contains(x)));
        if (name.Length == 0) return null;
        return new CompanyNameKey(name, string.Join(' ', words.Where(LegalForms.Contains).Order(StringComparer.Ordinal)));
    }

    public bool Matches(CompanyNameKey other) =>
        Name == other.Name && (LegalForm == other.LegalForm || LegalForm.Length == 0 || other.LegalForm.Length == 0);
}
