namespace Counterparties.Application.Abstractions.Customers.Views.Names;

/// <summary>«Юридичні особи та назви» of a client card: the primary entity first, then by the date they were added.</summary>
public sealed record CustomerNamesView(IReadOnlyList<LegalEntityView> LegalEntities, IReadOnlyList<CustomerAliasView> Aliases);
