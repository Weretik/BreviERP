using BuildingBlocks.Domain.Results;

namespace Counterparties.Domain.Customers.Profile;

/// <summary>«Вид діяльності» and «Кількість працівників» of a client card (CP-002 R-09); both may be empty.</summary>
public readonly record struct CustomerProfile(string? ActivityType, EmployeeCount? EmployeeCount)
{
    public const int ActivityMaxLength = 200;

    public static DomainResult<CustomerProfile> Create(string? activityType, string? employeeCount)
    {
        var activity = CustomerText.Optional(activityType, ActivityMaxLength, "activityType");
        if (activity.IsFailure) return activity.Error!;
        var employees = Profile.EmployeeCount.Create(employeeCount);
        if (employees.IsFailure) return employees.Error!;
        return new CustomerProfile(activity.Value, employees.Value);
    }
}
