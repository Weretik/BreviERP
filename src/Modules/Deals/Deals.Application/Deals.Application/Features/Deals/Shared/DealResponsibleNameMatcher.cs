using BuildingBlocks.Domain.Identifiers.People;
using Deals.Application.Abstractions.Identity;

namespace Deals.Application.Features.Deals.Shared;

/// <summary>
/// Finds the Brevi employee a responsible saved only as a name stands for (DEAL-003 D3): the same words with case, spaces, word order
/// («Прізвище Ім'я» or «Ім'я Прізвище») and the kind of apostrophe ignored. A
/// name two employees share matches no one, so a deal is never given to the wrong person.
/// </summary>
public sealed class DealResponsibleNameMatcher
{
    private readonly Dictionary<string, UserId?> _byName = new(StringComparer.OrdinalIgnoreCase);

    public DealResponsibleNameMatcher(IEnumerable<DealStaffMember> staff)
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
        string.Join(' ', name.Replace('’', '\'').Replace('ʼ', '\'').ToLowerInvariant()
            .Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Order(StringComparer.Ordinal));
}
