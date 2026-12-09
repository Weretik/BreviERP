using Crm.Application.Features.Tasks.Shared;
using Crm.Domain.Tasks;

namespace Crm.Application.Features.MyDay.Commands.CreateOwnTask;

/// <summary>«Моє завдання» of «Мій день» (LEAD-001 R-18): a task the signed-in user gives himself.</summary>
public sealed record CreateOwnTaskCommand(int UserId, CreateOwnTaskInput Input) : ICommand<Result<TaskDetailResponse>>;

public sealed record CreateOwnTaskInput(string Title, DateTimeOffset DueAt, string? Description);

public sealed class CreateOwnTaskValidator : AbstractValidator<CreateOwnTaskCommand>
{
    public CreateOwnTaskValidator()
    {
        RuleFor(x => x.UserId).GreaterThan(0);
        RuleFor(x => x.Input).NotNull();
        When(x => x.Input is not null, () =>
        {
            RuleFor(x => x.Input.Title).NotEmpty().WithMessage("Вкажіть назву завдання.")
                .MaximumLength(ManagerTaskLimits.TitleMaxLength)
                .WithMessage($"Назва до {ManagerTaskLimits.TitleMaxLength} символів.");
            RuleFor(x => x.Input.DueAt).NotEqual(default(DateTimeOffset)).WithMessage("Вкажіть строк завдання.");
            RuleFor(x => x.Input.Description).MaximumLength(ManagerTaskLimits.DescriptionMaxLength)
                .WithMessage($"Опис до {ManagerTaskLimits.DescriptionMaxLength} символів.");
        });
    }
}
