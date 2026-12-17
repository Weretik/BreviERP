namespace Identity.Domain.AccessTokens;

/// <summary>
/// The first characters of a token after <c>brv_</c> (CLI-001 D4): enough for a person to tell their tokens apart in
/// the list, far too few to guess the rest.
/// </summary>
public readonly record struct AccessTokenPrefix
{
    public const int Length = 8;

    private AccessTokenPrefix(string value) => Value = value;

    public string Value { get; }

    public static DomainResult<AccessTokenPrefix> From(string? value) =>
        value is { Length: Length } && value.All(IsBase64Url)
            ? new AccessTokenPrefix(value)
            : AccessTokenErrors.PrefixInvalid;

    private static bool IsBase64Url(char c) => char.IsAsciiLetterOrDigit(c) || c is '-' or '_';
}
