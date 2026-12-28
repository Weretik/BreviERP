namespace Warehouse.Application.Features.Stock.Shared.Plans;

/// <summary>A planned part of an item and how far issues covered it.</summary>
/// <param name="FabricCode">The planned fabric as in the plan; the pair is its alias group.</param>
/// <param name="Layer">Upper, Lining, Insulation or Fleece.</param>
/// <param name="StockId">The first stock line of that pair; null when the stock never held it.</param>
/// <param name="StockMeters">Metres of the pair (every line of the alias group in that colour).</param>
/// <param name="StockAvailable">The pair minus what open orders hold of it; informational.</param>
/// <param name="Missing">What of the plan is not written off yet and may still be moved to the usage (WH-D77); not booked.</param>
/// <param name="Returned">Metres of the planned pair returned to the stock (PRD-D74).</param>
/// <param name="Issued">Metres of the planned fabric and colour itself; a replacement has its own row in <c>Outside</c> (WH-D74).</param>
/// <param name="Consumed">What the item used of the part: issued minus returned.</param>
/// <param name="CutPlan">The plan of the products cut so far, P × n / N; the whole plan once everything is cut.</param>
/// <param name="Overuse">Used beyond the whole plan of the item (PRD-D77): a part cut does not make it overuse while the
/// fact stays within the plan for every product; zero within the plan.</param>
public sealed record FabricPlanPartResponse(
    string FabricCode,
    string Color,
    string ColorKey,
    string Layer,
    decimal Planned,
    decimal Covered,
    decimal Issued,
    decimal Reserved,
    int? StockId,
    decimal StockMeters,
    decimal StockAvailable,
    decimal Missing,
    decimal Returned,
    decimal Consumed,
    decimal CutPlan,
    decimal Overuse);
