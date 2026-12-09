using Identity.Domain.Authorization;

namespace Identity.Application.Security.Access;

/// <summary>
/// Policy names checked against «Права доступу»: <c>access:quotes</c> takes the action from the HTTP method,
/// <c>access:quotes:delete</c> names it, <c>access:media|model-passports</c> lets any of the pages through. Modules write
/// the same strings in their own access classes.
/// </summary>
public static class AccessPolicies
{
    public const string Prefix = "access:";

    public static string For(string area) => Prefix + area;

    public static string For(string area, AccessAction action) => $"{Prefix}{area}:{action.ToString().ToLowerInvariant()}";

    /// <summary>
    /// <c>access:media|model-passports</c>: any one of the pages lets the request through, for a read two pages share
    /// (a passport PDF is opened from «Бібліотека фото» and from «Паспорти моделей»).
    /// </summary>
    public static string ForAny(params string[] areas) => Prefix + string.Join(Separator, areas);

    private const char Separator = '|';

    /// <summary>
    /// Reads <c>access:area[|area...][:action]</c>; null when the name is not one or names an unknown page or action.
    /// <c>Area</c> is the first page, <c>Areas</c> all of them.
    /// </summary>
    public static (AccessArea Area, AccessAction? Action, IReadOnlyList<AccessArea> Areas)? Parse(string policyName)
    {
        if (!policyName.StartsWith(Prefix, StringComparison.Ordinal)) return null;
        var parts = policyName[Prefix.Length..].Split(':');
        if (parts.Length > 2) return null;
        var areas = parts[0].Split(Separator).Select(AccessCatalog.Find).ToList();
        if (areas.Count == 0 || areas.Any(x => x is null)) return null;
        IReadOnlyList<AccessArea> found = areas.Select(x => x!).ToList();
        if (parts.Length == 1) return (found[0], null, found);
        return Enum.TryParse<AccessAction>(parts[1], ignoreCase: true, out var action) && action != AccessAction.None
            ? (found[0], action, found)
            : null;
    }
}
