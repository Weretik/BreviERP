namespace Warehouse.Application.Features.Stock.Queries.GetFabricAvailability;

/// <param name="Stock">Physical balance of the pair; zero when the stock has never had it.</param>
/// <param name="Reserved">Held by the plans of open tasks (those created earlier than the new one).</param>
/// <param name="Free">Stock minus what is held, not below zero: what a new task can count on.</param>
public sealed record FabricAvailabilityPairResponse(
    string FabricCode,
    string Color,
    decimal Stock,
    decimal Reserved,
    decimal Free);

/// <summary>The asked pairs in the order they were asked.</summary>
public sealed record FabricAvailabilityResponse(IReadOnlyList<FabricAvailabilityPairResponse> Pairs);
