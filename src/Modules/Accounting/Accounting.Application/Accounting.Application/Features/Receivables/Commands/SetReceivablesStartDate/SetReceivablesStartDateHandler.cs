using Accounting.Application.Abstractions;
using Accounting.Application.Features.Receivables.Shared;
using Accounting.Domain.Receivables;
using BuildingBlocks.Application;

namespace Accounting.Application.Features.Receivables.Commands.SetReceivablesStartDate;

/// <summary>A set of one value under the record version: the same date again changes nothing, a stale version is 409.</summary>
public sealed class SetReceivablesStartDateHandler(IAccountingDbContext db, TimeProvider clock)
    : ICommandHandler<SetReceivablesStartDateCommand, Result<ReceivablesPolicyResponse>>
{
    public async ValueTask<Result<ReceivablesPolicyResponse>> Handle(SetReceivablesStartDateCommand command,
        CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        var policy = await db.ReceivablesPolicies.FirstOrDefaultAsync(x => x.Id == ReceivablesPolicyId.Single,
            cancellationToken);
        if ((policy?.Version ?? 0) != command.Version) return Result.Conflict(AccountingMessages.Stale);

        if (policy is null)
        {
            var created = ReceivablesPolicy.Create(command.StartDate, command.By, now);
            if (created.IsFailure) return created.Error!.ToResult<ReceivablesPolicyResponse>();
            policy = created.Value;
            db.ReceivablesPolicies.Add(policy);
        }
        else
        {
            var changed = policy.SetStartDate(command.StartDate, command.By, now);
            if (changed.IsFailure) return changed.Error!.ToResult<ReceivablesPolicyResponse>();
            if (!changed.Value) return ReceivablesPolicyResponse.From(policy);
        }

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            // Two first saves race on the one row, or two changes on one version.
            return Result.Conflict(AccountingMessages.Stale);
        }

        return ReceivablesPolicyResponse.From(policy);
    }
}
