using BuildingBlocks.Domain.Results;
using Counterparties.Domain.Customers.Aliases;
using Counterparties.Domain.Customers.History;

namespace Counterparties.Domain.Customers;

/// <summary>Alternative names of the card (CP-004 R-02): the search finds the card by each of them.</summary>
public sealed partial class Customer
{
    public const int MaxAliases = 30;

    private readonly List<CustomerAlias> _aliases = [];
    public IReadOnlyCollection<CustomerAlias> Aliases => _aliases;

    /// <summary>Adds a name (<paramref name="id"/> is null) or changes it; a name is not repeated inside the card.</summary>
    public DomainResult<CustomerAlias> SaveAlias(ChangeAuthor author, long expectedRevision, CustomerAliasId? id,
        string? name, DateTimeOffset now)
    {
        var current = CheckRevision(expectedRevision);
        if (current.IsFailure) return current.Error!;
        var alias = id is null ? null : _aliases.Find(x => x.Id == id);
        if (id is not null && alias is null) return CustomerAliasErrors.NotFound();
        if (alias is null && _aliases.Count >= MaxAliases) return CustomerAliasErrors.TooMany();
        if (IsDisplayName(name) || _aliases.Any(x => x != alias && x.IsNamed(name))) return CustomerAliasErrors.Duplicate();

        var before = alias?.Name;
        if (alias is null)
        {
            var created = CustomerAlias.Create(name, now);
            if (created.IsFailure) return created.Error!;
            alias = created.Value;
            alias.MoveTo(Id);
            _aliases.Add(alias);
        }
        else
        {
            var renamed = alias.Rename(name);
            if (renamed.IsFailure) return renamed.Error!;
        }

        if (before == alias.Name) return alias;
        RecordName(author, before is null ? CustomerChangeActions.AliasAdded : CustomerChangeActions.AliasChanged,
            alias.Name, before is null ? [] : [new CustomerFieldChange("Назва", before, alias.Name)], now);
        return alias;
    }

    public DomainResult RemoveAlias(ChangeAuthor author, long expectedRevision, CustomerAliasId id, DateTimeOffset now)
    {
        var current = CheckRevision(expectedRevision);
        if (current.IsFailure) return current;
        var alias = _aliases.Find(x => x.Id == id);
        if (alias is null) return CustomerAliasErrors.NotFound();
        _aliases.Remove(alias);
        RecordName(author, CustomerChangeActions.AliasRemoved, alias.Name, [], now);
        return DomainResult.Success();
    }

    /// <summary>The merged card's names, its own name too, so a search by it still finds the client.</summary>
    private void MoveAliasesFrom(Customer victim, DateTimeOffset now)
    {
        foreach (var alias in victim._aliases.ToArray())
        {
            if (HasName(alias.Name)) continue;
            victim._aliases.Remove(alias);
            alias.MoveTo(Id);
            _aliases.Add(alias);
        }

        if (HasName(victim.DisplayName)) return;
        var own = CustomerAlias.Create(victim.DisplayName, now).Value;
        own.MoveTo(Id);
        _aliases.Add(own);
    }

    private bool HasName(string name) => IsDisplayName(name) || _aliases.Any(x => x.IsNamed(name));

    private bool IsDisplayName(string? name) => name is not null && CustomerText.Normalize(name) == NormalizedName;
}
