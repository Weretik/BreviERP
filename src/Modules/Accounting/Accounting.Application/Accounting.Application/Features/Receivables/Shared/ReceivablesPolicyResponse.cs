using Accounting.Domain.Receivables;

namespace Accounting.Application.Features.Receivables.Shared;

/// <summary>«Дата початку обліку боргів клієнтів»; <c>Version</c> 0 while the director never set it (REC-001 R-01).</summary>
public sealed record ReceivablesPolicyResponse(DateOnly? StartDate, int Version, string? ChangedBy,
    DateTimeOffset? ChangedAt)
{
    public static readonly ReceivablesPolicyResponse None = new(null, 0, null, null);

    public static ReceivablesPolicyResponse From(ReceivablesPolicy? policy) => policy is null
        ? None
        : new(policy.StartDate, policy.Version, policy.ChangedBy, policy.ChangedAt);
}
