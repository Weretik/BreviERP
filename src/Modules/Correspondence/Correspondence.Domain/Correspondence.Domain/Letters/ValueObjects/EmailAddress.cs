namespace Correspondence.Domain.Letters.ValueObjects;

/// <summary>An e-mail address in lower case, the way letters and cards are compared (MAIL-001 R-04).</summary>
public readonly record struct EmailAddress
{
    public const int MaxLength = 254;

    private EmailAddress(string value) => Value = value;

    public string Value { get; }

    public static DomainResult<EmailAddress> Create(string? value)
    {
        var text = value?.Trim().ToLowerInvariant() ?? string.Empty;
        var at = text.IndexOf('@');
        return text.Length <= MaxLength && at > 0 && at == text.LastIndexOf('@') && at < text.Length - 1
               && !text.Any(x => char.IsWhiteSpace(x) || char.IsControl(x))
            ? new EmailAddress(text)
            : LetterErrors.AddressInvalid;
    }

    public override string ToString() => Value;
}
