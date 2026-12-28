namespace Warehouse.Application.Features.Stock.Shared.Issues;

/// <param name="IssuedQuantity">Products cut; null for issues before issues by cutting.</param>
/// <param name="Comparison">Plan and fact by planned part, for the products cut or, of «Фактична витрата», for <paramref name="UsedProducts"/>; empty when neither is known.</param>
/// <param name="UsedProducts">«Кількість виробів цього списання» (WH-D78); null for issues by cutting and older records.</param>
public sealed record FabricIssueResponse(
    int Id,
    DateOnly IssuedOn,
    string? Note,
    string CreatedByName,
    DateTimeOffset CreatedAt,
    bool IsReversed,
    DateTimeOffset? ReversedAt,
    string? ReversedByName,
    string? ReverseReason,
    int? IssuedQuantity,
    IReadOnlyList<FabricIssueComparisonResponse> Comparison,
    IReadOnlyList<FabricIssueLineResponse> Lines,
    int? UsedProducts);
