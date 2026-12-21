using BuildingBlocks.Domain.Identifiers.People;
using BuildingBlocks.Domain.Results;
using Counterparties.Domain.Customers.History;
using Counterparties.Domain.Customers.LegalEntities;

namespace Counterparties.Domain.Customers;

/// <summary>
/// Legal entities of the card (CP-004). While there is one, exactly one is primary, and the card's own
/// <see cref="LegalName"/> and <see cref="TaxIdentity"/> repeat it for the lists and modules that read them.
/// </summary>
public sealed partial class Customer
{
    public const int MaxLegalEntities = 30;

    private readonly List<CustomerLegalEntity> _legalEntities = [];
    public IReadOnlyCollection<CustomerLegalEntity> LegalEntities => _legalEntities;

    /// <summary>Adds an entity (<paramref name="id"/> is null) or changes it; the first one is always primary.</summary>
    public DomainResult<CustomerLegalEntity> SaveLegalEntity(ChangeAuthor author, long expectedRevision,
        CustomerLegalEntityId? id, string? name, string? taxCode, string? iban, string? address, bool primary,
        DateTimeOffset now)
    {
        var current = CheckRevision(expectedRevision);
        if (current.IsFailure) return current.Error!;
        var entity = id is null ? null : _legalEntities.Find(x => x.Id == id);
        if (id is not null && entity is null) return LegalEntityErrors.NotFound();
        if (entity is null && _legalEntities.Count >= MaxLegalEntities) return LegalEntityErrors.TooMany();
        var before = entity?.Details;
        var wasPrimary = entity?.IsPrimary;
        var details = LegalEntityDetails.Create(name, taxCode, iban, address, before);
        if (details.IsFailure) return details.Error!;
        if (_legalEntities.Any(x => x != entity && x.IsSameAs(details.Value))) return LegalEntityErrors.Duplicate();

        if (entity is null)
        {
            entity = CustomerLegalEntity.Create(details.Value, false, now);
            entity.MoveTo(Id);
            _legalEntities.Add(entity);
        }
        else
        {
            entity.Set(details.Value);
        }

        if (primary || !_legalEntities.Any(x => x.IsPrimary)) MakePrimary(entity);
        if (entity.IsPrimary) RepeatPrimary();
        var changes = CustomerChangeDiff.LegalEntity(before, wasPrimary, entity.Details, entity.IsPrimary);
        if (changes.Count == 0) return entity;
        RecordName(author, before is null ? CustomerChangeActions.LegalEntityAdded : CustomerChangeActions.LegalEntityChanged,
            entity.Name, changes, now);
        return entity;
    }

    /// <summary>Removes an entity; when it was primary, the oldest of the others takes its place.</summary>
    public DomainResult RemoveLegalEntity(ChangeAuthor author, long expectedRevision, CustomerLegalEntityId id,
        DateTimeOffset now)
    {
        var current = CheckRevision(expectedRevision);
        if (current.IsFailure) return current;
        var entity = _legalEntities.Find(x => x.Id == id);
        if (entity is null) return LegalEntityErrors.NotFound();
        _legalEntities.Remove(entity);
        if (entity.IsPrimary) PromoteOldest();
        RecordName(author, CustomerChangeActions.LegalEntityRemoved, entity.Name,
            CustomerChangeDiff.RemovedLegalEntity(entity.Details), now);
        return DomainResult.Success();
    }

    /// <summary>The card's own fields were edited: the primary entity follows them (the create form, an older Admin).</summary>
    private void FollowCardFields(DateTimeOffset now)
    {
        var primary = _legalEntities.Find(x => x.IsPrimary);
        if (LegalName is null && TaxIdentity is null)
        {
            if (primary is null) return;
            _legalEntities.Remove(primary);
            PromoteOldest();
            return;
        }

        var details = LegalEntityDetails.FromCard(LegalName ?? DisplayName, TaxIdentity, primary?.Iban, primary?.Address);
        if (primary is not null) primary.Set(details);
        else
        {
            primary = CustomerLegalEntity.Create(details, true, now);
            primary.MoveTo(Id);
            _legalEntities.Add(primary);
        }
    }

    /// <summary>Entities and names of the merged card (R-07); the same firm is not kept twice.</summary>
    private void MoveNamesFrom(Customer victim, DateTimeOffset now)
    {
        foreach (var entity in victim._legalEntities.ToArray())
        {
            if (_legalEntities.Any(x => x.IsSameAs(entity.Details))) continue;
            victim._legalEntities.Remove(entity);
            entity.SetPrimary(false);
            entity.MoveTo(Id);
            _legalEntities.Add(entity);
        }

        if (_legalEntities.Count > 0 && !_legalEntities.Any(x => x.IsPrimary)) PromoteOldest();
        MoveAliasesFrom(victim, now);
    }

    private void PromoteOldest()
    {
        if (_legalEntities.OrderBy(x => x.CreatedAt).ThenBy(x => x.Id.Value).FirstOrDefault() is { } next) MakePrimary(next);
        RepeatPrimary();
    }

    private void MakePrimary(CustomerLegalEntity entity)
    {
        foreach (var other in _legalEntities) other.SetPrimary(other == entity);
    }

    private void RepeatPrimary()
    {
        var primary = _legalEntities.Find(x => x.IsPrimary);
        LegalName = primary?.Name;
        TaxIdentity = primary?.TaxCode;
    }
}
