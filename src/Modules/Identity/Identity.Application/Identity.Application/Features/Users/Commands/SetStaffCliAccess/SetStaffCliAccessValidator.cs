using FluentValidation;

namespace Identity.Application.Features.Users.Commands.SetStaffCliAccess;

public sealed class SetStaffCliAccessValidator : AbstractValidator<SetStaffCliAccessCommand>
{
    public SetStaffCliAccessValidator()
    {
        RuleFor(x => x.UserId).GreaterThan(0).WithMessage("Невідомий користувач.");
    }
}
