namespace Deals.Application.Abstractions.KeepinCrm;

/// <summary>
/// Clients of «Клієнти» by their KeepinCRM client id, in one batched call for the whole import (never per deal).
/// Ids without a client are missing from the answer.
/// </summary>
public interface IKeepinCrmCustomerLookup
{
    Task<IReadOnlyDictionary<string, KeepinCrmCustomerMatch>> FindAsync(IReadOnlyCollection<string> keepinClientIds,
        CancellationToken cancellationToken);
}

/// <summary>A Brevi client found for a KeepinCRM client: its public id and current name.</summary>
public sealed record KeepinCrmCustomerMatch(Guid PublicId, string Name);
