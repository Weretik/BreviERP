namespace Counterparties.Application.Abstractions.Customers.Views;

/// <param name="ActivityType">«Вид діяльності» (CP-002 R-09).</param>
/// <param name="ResponsibleUserId">«Відповідальний менеджер»: the staff account, null for a KeepinCRM name that matched no employee (CP-002 R-10).</param>
/// <param name="EmployeeCount">«Кількість працівників»: a number or a range as written, such as «40–100» (CP-002 R-09).</param>
/// <param name="CreatedAt">When the client was created: in Brevi, or in KeepinCRM for a client from there (CP-002 R-01).</param>
public sealed record CustomerDetail(Guid PublicId, string Kind, string DisplayName, string? LegalName, string? TaxIdentity,
    int OwnerId, bool Active, long Revision, DateTimeOffset UpdatedAt, bool CanEdit, bool CanMerge,
    IReadOnlyList<CustomerContactView> Contacts, IReadOnlyList<ExternalIdentityView> ExternalIdentities,
    DateTimeOffset CreatedAt, string? ActivityType = null, string? EmployeeCount = null, int? ResponsibleUserId = null,
    string? ResponsibleName = null);
