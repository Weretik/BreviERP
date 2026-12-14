namespace Production.Application.Features.Passports.Queries.GetProductionOrderPassports;

/// <summary>«Друк завдання + паспорт моделі»: which items of a task have a model passport (PRD-D73).</summary>
public sealed record GetProductionOrderPassportsQuery(int OrderId) : IQuery<Result<ProductionOrderPassportsResponse>>;
