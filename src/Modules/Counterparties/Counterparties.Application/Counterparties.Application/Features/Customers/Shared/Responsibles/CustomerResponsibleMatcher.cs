using Counterparties.Application.Abstractions.Customers.Staff;

namespace Counterparties.Application.Features.Customers.Shared.Responsibles;

/// <summary>
/// Finds the Brevi employee a KeepinCRM responsible names (CP-002 R-10): the same words with case, spaces, word order and
/// the kind of apostrophe ignored. A name two employees share matches no one, so a client is never given to the wrong
/// person.
/// </summary>
public sealed class CustomerResponsibleMatcher
{
    private readonly Dictionary<string, CustomerStaffMember?> _byName = new(StringComparer.OrdinalIgnoreCase);

    public CustomerResponsibleMatcher(IEnumerable<CustomerStaffMember> staff)
    {
        ArgumentNullException.ThrowIfNull(staff);
        foreach (var member in staff)
        {
            var key = Key(member.Name);
            if (key.Length == 0) continue;
            _byName[key] = _byName.ContainsKey(key) ? null : member;
        }
    }

    public static CustomerResponsibleMatcher Empty { get; } = new([]);

    public CustomerStaffMember? Find(string? name) => name is null ? null : _byName.GetValueOrDefault(Key(name));

    private static string Key(string name) =>
        string.Join(' ', name.Replace('’', '\'').Replace('ʼ', '\'').ToLowerInvariant()
            .Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Order(StringComparer.Ordinal));
}
