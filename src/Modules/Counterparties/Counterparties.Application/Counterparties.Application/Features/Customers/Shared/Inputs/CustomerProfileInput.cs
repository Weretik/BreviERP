using Counterparties.Domain.Customers.Profile;

namespace Counterparties.Application.Features.Customers.Shared.Inputs;

/// <summary>«Вид діяльності» and «Кількість працівників» (CP-002 R-09); empty values clear them.</summary>
public sealed record CustomerProfileInput(string? ActivityType, string? EmployeeCount)
{
    public DomainResult<CustomerProfile> ToProfile() => CustomerProfile.Create(ActivityType, EmployeeCount);
}
