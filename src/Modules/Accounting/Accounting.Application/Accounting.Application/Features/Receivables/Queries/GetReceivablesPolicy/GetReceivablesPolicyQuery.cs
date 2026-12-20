using Accounting.Application.Features.Receivables.Shared;

namespace Accounting.Application.Features.Receivables.Queries.GetReceivablesPolicy;

/// <summary>«Дата початку обліку боргів клієнтів» for the settings page and the client card (REC-001 R-01).</summary>
public sealed record GetReceivablesPolicyQuery : IQuery<Result<ReceivablesPolicyResponse>>;
