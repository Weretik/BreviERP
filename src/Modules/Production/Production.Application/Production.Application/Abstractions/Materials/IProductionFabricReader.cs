namespace Production.Application.Abstractions.Materials;

/// <summary>Fabrics of «Тканини» (Reference) by id; implemented in the host.</summary>
public interface IProductionFabricReader
{
    Task<IReadOnlyList<ProductionFabric>> ListAsync(CancellationToken cancellationToken);
}

/// <param name="Price">Price per metre of «Тканини», UAH; values the stock.</param>
/// <param name="Composition">«Склад», for example «100% бавовна»; null when not set.</param>
/// <param name="Density">«Щільність», g/m²; null when not set.</param>
public sealed record ProductionFabric(
    int Id, string? Code, string Name, decimal? Price = null, string? Composition = null, string? Density = null);
