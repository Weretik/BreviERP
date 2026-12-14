using BuildingBlocks.Domain.Identifiers.People;
using Deals.Application.Abstractions.Identity;

namespace Deals.Application.Features.Deals.Commands.ImportDealsFromKeepinCrm.Source;

/// <summary>
/// Finds the Brevi employee a KeepinCRM responsible names (DEAL-003 D3): the same name with case and spaces ignored. A
/// name two employees share matches no one, so a deal is never given to the wrong person.
/// </summary>
public sealed class KeepinCrmResponsibleMatcher
{
    private readonly Dictionary<string, UserId?> _byName = new(StringComparer.OrdinalIgnoreCase);

    public KeepinCrmResponsibleMatcher(IEnumerable<DealStaffMember> staff)
    {
        ArgumentNullException.ThrowIfNull(staff);
        foreach (var member in staff)
        {
            var key = Key(member.Name);
            if (key.Length == 0) continue;
            _byName[key] = _byName.ContainsKey(key) ? null : new UserId(member.Id);
        }
    }

    public UserId? Find(string? name) => name is null ? null : _byName.GetValueOrDefault(Key(name));

    private static string Key(string name) =>
        string.Join(' ', name.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
}
