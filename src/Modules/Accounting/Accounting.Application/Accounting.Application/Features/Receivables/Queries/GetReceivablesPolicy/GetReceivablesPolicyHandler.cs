using Accounting.Application.Abstractions;
using Accounting.Application.Features.Receivables.Shared;

namespace Accounting.Application.Features.Receivables.Queries.GetReceivablesPolicy;

public sealed class GetReceivablesPolicyHandler(IAccountingDbContext db)
    : IQueryHandler<GetReceivablesPolicyQuery, Result<ReceivablesPolicyResponse>>
{
    public async ValueTask<Result<ReceivablesPolicyResponse>> Handle(GetReceivablesPolicyQuery query,
        CancellationToken cancellationToken) =>
        ReceivablesPolicyResponse.From(await ReceivablesReads.PolicyAsync(db, cancellationToken));
}
