using Counterparties.Application.Features.Suppliers.Commands.ResolveSupplierNames;
using Counterparties.Contracts.Suppliers;
using Counterparties.Domain.Suppliers;
using Mediator;

namespace Counterparties.Infrastructure.Contracts.Suppliers;

/// <summary>
/// Supplier names of «Довідники» sheet imports through the Counterparties resolve command. A name longer than a supplier
/// name can be is cut to <see cref="Supplier.NameMaxLength"/> first, as Reference did before CP-001 (a new supplier got
/// the cut name), so a long sheet cell is not a validation error; the answer keeps the names as the caller gave them.
/// </summary>
internal sealed class SupplierRegistry(ISender sender) : ISupplierRegistry
{
    public async Task<SupplierNameResolution> ResolveAsync(IReadOnlyCollection<string?> names, bool createMissing,
        CancellationToken cancellationToken)
    {
        if (names.Count == 0) return new SupplierNameResolution(new Dictionary<string, int>(), []);
        var resolved = await sender.Send(new ResolveSupplierNamesCommand(names.Select(Cut).ToList(), createMissing),
            cancellationToken);
        var ids = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var name in names)
            ids[name?.Trim() ?? string.Empty] = resolved.IdOf(Cut(name));
        return new SupplierNameResolution(ids, resolved.NewSuppliers);
    }

    private static string? Cut(string? name)
    {
        var trimmed = name?.Trim();
        return trimmed is { Length: > Supplier.NameMaxLength } ? trimmed[..Supplier.NameMaxLength].TrimEnd() : trimmed;
    }
}
