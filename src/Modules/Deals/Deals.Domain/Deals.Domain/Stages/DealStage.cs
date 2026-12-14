using BuildingBlocks.Domain.Entity;
using Deals.Domain.Deals;

namespace Deals.Domain.Stages;

/// <summary>
/// A stage of «Етапи угод» (DEAL-003 D2): the ordered list the deal form offers. A deal keeps the stage's name as a
/// snapshot, so renaming or removing a stage changes no deal.
/// </summary>
public sealed class DealStage : IAggregateRoot
{
    public const int NameMaxLength = Deal.NameMaxLength;
    public const int MaxStages = 100;

    private DealStage()
    {
        Name = string.Empty;
    }

    private DealStage(DealStageId id, string name, int position)
    {
        Id = id;
        Name = name;
        Position = position;
    }

    public DealStageId Id { get; private set; }
    public string Name { get; private set; }

    /// <summary>Place in the list, from 1.</summary>
    public int Position { get; private set; }

    public static DealStage Create(string name, int position, DateTimeOffset now) =>
        new(DealStageId.New(now), name, position);

    /// <summary>The same stage typed again: its spelling and place in the list.</summary>
    public void Rename(string name, int position)
    {
        Name = name;
        Position = position;
    }

    /// <summary>A typed list made clean: trimmed, empty removed, each name once (case ignored), within the limits.</summary>
    public static DomainResult<IReadOnlyList<string>> CleanList(IEnumerable<string?> names)
    {
        ArgumentNullException.ThrowIfNull(names);
        var list = names.Select(Deal.Clean).OfType<string>().ToList();
        if (list.Count > MaxStages) return DealStageErrors.TooMany;
        if (list.Any(x => x.Length > NameMaxLength)) return DealStageErrors.NameTooLong;
        if (list.Distinct(StringComparer.OrdinalIgnoreCase).Count() != list.Count) return DealStageErrors.Duplicate;
        return DomainResult<IReadOnlyList<string>>.Success(list);
    }

    /// <summary>
    /// Whether a deal may get this stage (DEAL-003 R-04): none, one of the list, or the stage the deal already has.
    /// </summary>
    public static bool Allows(string? stage, IReadOnlyCollection<string> list, string? current)
    {
        ArgumentNullException.ThrowIfNull(list);
        var name = Deal.Clean(stage);
        return name is null || name == Deal.Clean(current) || list.Contains(name, StringComparer.Ordinal);
    }
}
