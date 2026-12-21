using Accounting.Domain.Counterparties;

namespace Accounting.Application.Features.Statements.Shared.Responses;

/// <summary>The client's legal entity that paid or was paid, as it was when chosen (CP-004 R-05).</summary>
public sealed record FinanceLegalEntityResponse(Guid Id, string Name, string? TaxCode)
{
    internal static FinanceLegalEntityResponse? From(CounterpartyLegalEntity? entity) =>
        entity is { } x ? new FinanceLegalEntityResponse(x.Id.Value, x.Name, x.TaxCode) : null;
}
