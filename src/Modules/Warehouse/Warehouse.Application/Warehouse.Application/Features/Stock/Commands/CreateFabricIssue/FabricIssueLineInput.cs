namespace Warehouse.Application.Features.Stock.Commands.CreateFabricIssue;

/// <summary>A line of an issue by cutting: real metres of one pair of the stock.</summary>
/// <param name="FabricCode">Any code of the fabric's alias group, as «Залишки» show it.</param>
/// <param name="ExpectedVersion">The pair version the form showed; null skips the check.</param>
/// <param name="PlanFabricCode">With <paramref name="PlanColorKey"/>: the planned part this line is for; null: «Фактична витрата» finds it itself (WH-D71), an issue by cutting has none.</param>
/// <param name="Layer">Role of a line that names no part: Upper, Lining, Insulation or Fleece; it closes only a part of that role; null when unknown.</param>
/// <param name="UsedOn">«Фактична витрата»: the day this fabric was really used; null takes the issue date.</param>
public sealed record FabricIssueLineInput(
    string FabricCode,
    string Color,
    string? ExpectedVersion,
    decimal Meters,
    string? PlanFabricCode,
    string? PlanColorKey,
    string? Layer,
    string? Note,
    DateOnly? UsedOn = null);
