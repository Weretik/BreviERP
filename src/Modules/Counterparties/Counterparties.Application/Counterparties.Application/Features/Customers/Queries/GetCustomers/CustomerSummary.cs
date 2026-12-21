using Counterparties.Domain.Customers;

namespace Counterparties.Application.Features.Customers.Queries.GetCustomers;

public sealed record CustomerSummary(Guid PublicId, string Kind, string DisplayName, string? LegalName, string? TaxIdentity, int OwnerId, bool Active, long Revision, DateTimeOffset UpdatedAt,
    string? KeepinCrmId = null, string? ContactName = null, IReadOnlyList<string>? Phones = null,
    DateTimeOffset? KeepinSyncedAt = null, string? ActivityType = null, string? EmployeeCount = null,
    string? ResponsibleName = null);
