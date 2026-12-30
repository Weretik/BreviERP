namespace Correspondence.Domain.Letters.ValueObjects;

/// <summary>Texts of a letter as they are stored: trimmed, without NUL (PostgreSQL refuses it), cut to a length.</summary>
public static class LetterText
{
    public static string Clean(string? value) => (value ?? string.Empty).Replace("\0", string.Empty).Trim();

    public static string Clean(string? value, int length) => Cut(Clean(value), length);

    /// <summary>At most <paramref name="length"/> characters; a surrogate pair is never split.</summary>
    public static string Cut(string value, int length)
    {
        if (value.Length <= length) return value;
        return char.IsHighSurrogate(value[length - 1]) ? value[..(length - 1)] : value[..length];
    }
}
