using Production.Application.Features.Orders.Shared.Validation;
namespace Production.Application.Features.Work.Shared;

/// <summary>A record of «Журнал робіт».</summary>
/// <param name="Kind">Sewing or Cutting.</param>
/// <param name="Rate">The item's sewing rate in UAH when the work was recorded.</param>
/// <param name="Amount">The pay in UAH as «Зарплата» counts it: cutting by its share of the rate, a closed month as it
/// was kept. A cancelled record shows what it would pay and counts in no total.</param>
public sealed record ProductionWorkResponse(
    int Id,
    int OrderId,
    int OrderNumber,
    string ClientName,
    int ItemId,
    string ModelName,
    int EmployeeId,
    string EmployeeName,
    string Kind,
    int Quantity,
    DateOnly WorkDate,
    bool OverPlan,
    string? Reason,
    string? Comment,
    decimal Rate,
    decimal Amount,
    bool IsVoided,
    DateTimeOffset? VoidedAt,
    string? VoidedByName,
    string? VoidReason,
    string CreatedByName,
    DateTimeOffset CreatedAt);
