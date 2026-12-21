using Counterparties.Domain.Customers.Profile;

namespace Counterparties.Application.Features.Customers.Shared.Inputs;

public sealed class CustomerProfileInputValidator : AbstractValidator<CustomerProfileInput>
{
    public CustomerProfileInputValidator()
    {
        RuleFor(x => x.ActivityType).MaximumLength(CustomerProfile.ActivityMaxLength)
            .WithMessage($"Вид діяльності — не довше {CustomerProfile.ActivityMaxLength} символів.");
        RuleFor(x => x.EmployeeCount).MaximumLength(EmployeeCount.MaxLength)
            .WithMessage($"Кількість працівників — не довше {EmployeeCount.MaxLength} символів.")
            .Must(x => EmployeeCount.Create(x).IsSuccess)
            .WithMessage("Кількість працівників: вкажіть число або діапазон, наприклад 25 або 40–100.");
    }
}
