namespace Counterparties.Application.Features.Suppliers.Queries.GetSuppliers;

public sealed record SupplierRowDTO(
    int Id,
    string Name,
    string? Link,
    string? ContactPerson,
    string? PhoneNumber,
    string? Notes,
    string? Email,
    string? PurchaseCategories,
    string? Tags,
    bool IsActive,
    string? KeepinCrmId,
    DateTimeOffset? KeepinSyncedAt);
