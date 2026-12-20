namespace Accounting.Application.Features.Receivables.Queries.GetCustomerSettlement;

/// <summary>«Взаєморозрахунки» of a client card (REC-001 R-02, R-03); the client by its public id.</summary>
public sealed record GetCustomerSettlementQuery(Guid CustomerId) : IQuery<Result<CustomerSettlementResponse>>;
