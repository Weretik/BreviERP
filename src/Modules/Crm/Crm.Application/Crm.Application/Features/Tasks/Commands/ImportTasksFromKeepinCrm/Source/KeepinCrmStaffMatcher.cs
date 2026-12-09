using BuildingBlocks.Domain.Identifiers.People;
using Crm.Application.Abstractions.Tasks;
using Crm.Domain.Tasks.ValueObjects;

namespace Crm.Application.Features.Tasks.Commands.ImportTasksFromKeepinCrm.Source;

/// <summary>
/// A KeepinCRM user as a Brevi user (TSK-002 R-04): by e-mail first, then by full name; both ignore case and extra
/// spaces. A name two Brevi users share matches nobody.
/// </summary>
public sealed class KeepinCrmStaffMatcher
{
    private readonly Dictionary<string, TaskStaffMember> _byEmail = new(StringComparer.Ordinal);
    private readonly Dictionary<string, TaskStaffMember?> _byName = new(StringComparer.Ordinal);

    public KeepinCrmStaffMatcher(IEnumerable<TaskStaffMember> staff)
    {
        ArgumentNullException.ThrowIfNull(staff);
        foreach (var member in staff)
        {
            if (Key(member.Email) is { } email) _byEmail.TryAdd(email, member);
            if (Key(member.Name) is { } name)
                _byName[name] = _byName.ContainsKey(name) ? null : member;
        }
    }

    public ManagerTaskPerson? Find(KeepinCrmPerson? person)
    {
        if (person is null) return null;
        var member = (Key(person.Email) is { } email ? _byEmail.GetValueOrDefault(email) : null)
                     ?? (Key(person.Name) is { } name ? _byName.GetValueOrDefault(name) : null);
        return member is null ? null : new ManagerTaskPerson(new UserId(member.UserId), member.Name);
    }

    private static string? Key(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        return string.Join(' ', value.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))
            .ToLowerInvariant();
    }
}
