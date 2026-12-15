namespace Identity.Domain.AccessTokens;

/// <summary>
/// The SHA-256 of a token as 64 lowercase hex characters (CLI-001 D4). The database keeps only this: the token itself
/// is shown once and never stored, so a copy of the database holds no working token.
/// </summary>
public readonly record struct AccessTokenHash
{
    public const int Length = 64;

    private AccessTokenHash(string value) => Value = value;

    public string Value { get; }

    public static DomainResult<AccessTokenHash> From(string? hex) =>
        hex is { Length: Length } && hex.All(IsLowerHex)
            ? new AccessTokenHash(hex)
            : AccessTokenErrors.HashInvalid;

    private static bool IsLowerHex(char c) => c is >= '0' and <= '9' or >= 'a' and <= 'f';
}
