using Microsoft.AspNetCore.Authorization;

namespace Identity.Api.Access;

/// <summary>
/// A page of «Права доступу» by its key and, when the policy names it, the action (<c>view</c>, <c>edit</c>...);
/// otherwise the HTTP method decides. <paramref name="OtherAreaKeys"/> are further pages any of which also lets the
/// request through (<c>access:media|model-passports</c>).
/// </summary>
public sealed record AccessRequirement(string AreaKey, string? Action, IReadOnlyList<string>? OtherAreaKeys = null)
    : IAuthorizationRequirement
{
    /// <summary>Every page of the requirement, the main one first.</summary>
    public IEnumerable<string> AreaKeys => OtherAreaKeys is null ? [AreaKey] : [AreaKey, .. OtherAreaKeys];
}
