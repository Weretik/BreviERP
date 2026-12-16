using System.Buffers;
using System.Security.Cryptography;
using Identity.Domain.AccessTokens;

namespace Identity.Infrastructure.Integrations.AspNetIdentity.AccessTokens;

/// <summary>
/// The shape of a token (CLI-001 D1, D4): <c>brv_</c> and 43 base64url characters (32 random bytes). The same SHA-256
/// is used when a token is made and when it signs in, so the two always agree.
/// </summary>
internal static class AccessTokenFormat
{
    public const string Marker = "brv_";
    public const int RandomBytes = 32;
    public const int Length = 47; // "brv_" + 43

    /// <summary>Whether <paramref name="value"/> looks like a token at all, before any database read.</summary>
    public static bool IsWellFormed(string value) =>
        value.Length == Length && value.StartsWith(Marker, StringComparison.Ordinal)
        && value.AsSpan(Marker.Length).IndexOfAnyExcept(Base64UrlChars) < 0;

    public static AccessTokenHash HashOf(string token) =>
        AccessTokenHash.From(Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(token)))).Value;

    public static AccessTokenPrefix PrefixOf(string token) =>
        AccessTokenPrefix.From(token.Substring(Marker.Length, AccessTokenPrefix.Length)).Value;

    private static readonly SearchValues<char> Base64UrlChars =
        SearchValues.Create("ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789-_");
}
