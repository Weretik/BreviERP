namespace Warehouse.Application.Features.Stock.Commands.CreateFabricIssue;

/// <summary>
/// «Видача» by actual cutting: products cut now and the real fabric (TZ §7), or «Фактична витрата» (WH-D69): no cut
/// count and a day on every line.
/// </summary>
/// <param name="PlanVersion">The plan version the form showed (0 before the first issue).</param>
/// <param name="IssuedQuantity">Products cut; null for «Фактична витрата», compared with the whole plan.</param>
public sealed record CreateFabricIssueInput(
    Guid OperationId,
    int OrderVersion,
    int PlanVersion,
    DateOnly IssuedOn,
    int? IssuedQuantity,
    string? Note,
    IReadOnlyList<FabricIssueLineInput> Lines);
