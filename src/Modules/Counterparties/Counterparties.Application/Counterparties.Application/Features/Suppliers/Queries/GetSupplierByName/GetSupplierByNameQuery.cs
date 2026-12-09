using Counterparties.Contracts.Suppliers;

namespace Counterparties.Application.Features.Suppliers.Queries.GetSupplierByName;

/// <summary>The supplier with exactly this name, for a fabric or accessory form; null when there is none.</summary>
public sealed record GetSupplierByNameQuery(string Name) : IQuery<SupplierInfo?>;
