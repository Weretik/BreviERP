namespace Content.Domain.Redirects;

/// <summary>How an address of a redirect is written and checked (CNT-005 R-01, R-02).</summary>
public static class SiteRedirectRules
{
    public const int PathMaxLength = 500;
    public const int NoteMaxLength = 200;
    public const int MaxRedirects = 10_000;

    /// <summary>
    /// The language prefixes of the new site: Ukrainian pages have none (<c>/catalog/x</c>), Russian pages are under
    /// <c>/ru</c> (<c>/ru/catalog/x</c>).
    /// </summary>
    public static readonly IReadOnlyList<string> SiteLocales = ["", "/ru"];

    /// <summary>The prefix Ukrainian pages had before 2026-12-07; the site answers it with a 301 to the address without it.</summary>
    public const string RetiredUkrainianPrefix = "/uk";

    /// <summary>The home page of the new site, a target only.</summary>
    public const string Home = "/";

    /// <summary>
    /// The path of an address as the site compares it: a full link loses its scheme and host, the query and fragment
    /// are dropped, percent-encoding is decoded, repeated and trailing slashes go, letters become lower case. Null
    /// when nothing is left, the result is the site root, it is longer than <see cref="PathMaxLength"/>, or it has
    /// spaces or control characters.
    /// </summary>
    public static string? Normalize(string? address)
    {
        if (string.IsNullOrWhiteSpace(address)) return null;
        var value = address.Trim();
        if (value.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
            value.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
        {
            if (!Uri.TryCreate(value, UriKind.Absolute, out var uri)) return null;
            value = uri.AbsolutePath;
        }

        var cut = value.IndexOfAny(['?', '#']);
        if (cut >= 0) value = value[..cut];
        try
        {
            value = Uri.UnescapeDataString(value);
        }
        catch (UriFormatException)
        {
            return null;
        }

        var segments = value.Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (segments.Length == 0) return null;
        var path = "/" + string.Join('/', segments).ToLowerInvariant();
        if (path.Length > PathMaxLength || path.Any(c => char.IsWhiteSpace(c) || char.IsControl(c))) return null;
        return path;
    }

    /// <summary>
    /// The path of a target page as it is kept: <see cref="Normalize"/>, the site root is <see cref="Home"/>, and an
    /// address with the retired <c>/uk</c> prefix loses it (<c>/uk/catalog/x</c> → <c>/catalog/x</c>, <c>/uk</c> →
    /// <c>/</c>), so a link copied from an old preview still works. Null when the address is not a path.
    /// </summary>
    public static string? NormalizeTarget(string? address)
    {
        if (string.IsNullOrWhiteSpace(address)) return null;
        var path = Normalize(address);
        if (path is null) return IsRoot(address) ? Home : null;
        if (path == RetiredUkrainianPrefix) return Home;
        return path.StartsWith(RetiredUkrainianPrefix + "/", StringComparison.Ordinal)
            ? path[RetiredUkrainianPrefix.Length..]
            : path;
    }

    /// <summary>A target as <see cref="NormalizeTarget"/> keeps it: the home page or a normalized page path.</summary>
    public static bool IsSitePath(string? path) => path is not null && NormalizeTarget(path) == path;

    private static bool IsRoot(string address)
    {
        var value = address.Trim();
        if (Uri.TryCreate(value, UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps))
            value = uri.AbsolutePath;
        var cut = value.IndexOfAny(['?', '#']);
        if (cut >= 0) value = value[..cut];
        return value.Length > 0 && value.All(c => c == '/');
    }
}
