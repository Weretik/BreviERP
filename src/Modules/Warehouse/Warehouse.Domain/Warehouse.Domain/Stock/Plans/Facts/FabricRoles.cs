using System.Text.RegularExpressions;

namespace Warehouse.Domain.Stock.Plans.Facts;

/// <summary>
/// The role a used fabric really had in the product (WH-D76). The form offers «Верх» first and old records name no role,
/// so lining and insulation are told by the name of the fabric, never taken for the main fabric.
/// </summary>
public static partial class FabricRoles
{
    /// <summary>
    /// A fabric the plan has keeps its planned role; then the role its name says, the role stated, the role of the part
    /// it names. Null when nothing tells it: such a fabric is not a replacement of anything.
    /// </summary>
    public static FabricLayer? Of(IReadOnlyList<FabricItemPlanPart> plan, string fabricCode, string fabricName,
        FabricLayer? stated, FabricPlanKey? named = null)
    {
        var planned = plan.Where(x => FabricAliases.Canonical(x.FabricCode) == FabricAliases.Canonical(fabricCode))
            .Select(x => x.Layer).ToList();
        if (planned.Count > 0 && (stated is null || planned.Contains(stated.Value))) return stated ?? planned.Min();
        if (stated is null or FabricLayer.Upper && Extra(fabricName) is { } extra) return extra;
        return stated ?? plan.FirstOrDefault(x => x.Key == named)?.Layer;
    }

    /// <summary>Lining and insulation by the name in «Тканини»; null for any other fabric.</summary>
    public static FabricLayer? Extra(string fabricName) =>
        LiningName().IsMatch(fabricName) ? FabricLayer.Lining
        : InsulationName().IsMatch(fabricName) ? FabricLayer.Insulation
        : null;

    [GeneratedRegex(@"^\s*(тканина\s+|ткань\s+)?(підклад|подклад)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex LiningName();

    [GeneratedRegex(@"^\s*(синтепон|синтепух|утеплювач|утеплитель)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex InsulationName();
}
