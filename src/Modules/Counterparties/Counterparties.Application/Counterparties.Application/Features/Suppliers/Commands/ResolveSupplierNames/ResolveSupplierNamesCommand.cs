using Counterparties.Contracts.Suppliers;

namespace Counterparties.Application.Features.Suppliers.Commands.ResolveSupplierNames;

/// <summary>
/// The suppliers named in the rows of a «Довідники» sheet import (fabrics, accessories). With
/// <paramref name="CreateMissing"/> false it saves nothing (preview); with true it saves the new manual suppliers.
/// </summary>
public sealed record ResolveSupplierNamesCommand(IReadOnlyCollection<string?> Names, bool CreateMissing)
    : ICommand<SupplierNameResolution>;
