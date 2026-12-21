using Accounting.Domain.Counterparties;
using BuildingBlocks.Domain.Identifiers.People;

namespace Accounting.Application.Features.Counterparties.Shared;

/// <summary>
/// Adds the chosen legal entity to a counterparty (CP-004 R-05): it must belong to the client; the entity the record
/// already has keeps its old name and code, even when it was removed from the card.
/// </summary>
internal static class CounterpartyLegalEntities
{
    /// <param name="savedLink">The counterparty the record has now; null for a new one.</param>
    public static async Task<DomainResult<CounterpartyState?>> ChooseAsync(CounterpartyReaders readers,
        CounterpartyState? state, Guid? legalEntityId, CounterpartyLink? savedLink, CounterpartyLegalEntity? saved,
        CancellationToken cancellationToken)
    {
        if (state is null || CustomerLegalEntityId.FromNullable(legalEntityId) is not { } id)
            return DomainResult<CounterpartyState?>.Success(state);
        if (state.Link.Kind != CounterpartyKind.Client) return CounterpartyLegalEntity.NotFound();
        if (state.Link == savedLink && saved is { } kept && kept.Id == id) return state with { LegalEntity = kept };
        if (await readers.Customers.FindLegalEntityAsync(Guid.Parse(state.Link.Id), id.Value, cancellationToken) is not { } found)
            return CounterpartyLegalEntity.NotFound();
        var entity = CounterpartyLegalEntity.Create(id, found.Name, found.TaxCode);
        return entity.IsFailure ? entity.Error! : state with { LegalEntity = entity.Value };
    }
}
