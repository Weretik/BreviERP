namespace Warehouse.Application.Features.Stock.Shared.Issues;

/// <summary>
/// A movement of an issue line, as a row of «Фактична витрата» (WH-D69): the stock line it was spent from, its day and
/// metres. «Виправити» and «Скасувати» send <paramref name="Revision"/> back to the movement edit and void.
/// </summary>
/// <param name="Meters">Metres spent (positive); zero while voided.</param>
/// <param name="CanEdit">Not taken back by a «Сторно»: the movement may be edited, voided or restored.</param>
public sealed record FabricIssueMovementResponse(
    int Id,
    int StockId,
    int Revision,
    DateOnly OperationDate,
    string FabricCode,
    string FabricName,
    string Color,
    decimal Meters,
    string? Note,
    string CreatedByName,
    DateTimeOffset CreatedAt,
    bool IsVoided,
    bool CanEdit);
