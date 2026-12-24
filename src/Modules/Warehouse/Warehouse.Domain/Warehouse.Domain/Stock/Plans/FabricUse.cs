namespace Warehouse.Domain.Stock.Plans;

/// <summary>A fabric and colour a row of «Фактична витрата» spent, for the search of its planned part (WH-D71).</summary>
/// <param name="FabricCode">Any code of the fabric's alias group.</param>
/// <param name="Layer">The role the row says; it closes only parts of that role. Null: any.</param>
/// <param name="Named">The planned part the row names itself; null when the plan decides.</param>
public readonly record struct FabricUse(string FabricCode, string ColorKey, FabricLayer? Layer = null,
    FabricItemPlanPart? Named = null);
