namespace Production.Application.Features.Orders.Queries.GetProductionQuoteDraft.Results;

/// <summary>The active client card of the КП with its current name; the order form picks it (таблиця п.63).</summary>
public sealed record ProductionQuoteDraftCustomer(Guid PublicId, string Name);
