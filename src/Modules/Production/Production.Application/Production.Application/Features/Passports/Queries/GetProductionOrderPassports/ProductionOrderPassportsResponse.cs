namespace Production.Application.Features.Passports.Queries.GetProductionOrderPassports;

/// <summary>The passports of a task's items, in card order.</summary>
public sealed record ProductionOrderPassportsResponse(int OrderId, IReadOnlyList<ProductionItemPassportResponse> Items);

/// <param name="HasPassport">False: the print names the model and still prints the task sheet.</param>
/// <param name="PageCount">Null when the PDF was not counted on upload.</param>
public sealed record ProductionItemPassportResponse(int ItemId, int Position, string? ModelCode, string ModelName,
    bool HasPassport, string? FileName, int? PageCount);
