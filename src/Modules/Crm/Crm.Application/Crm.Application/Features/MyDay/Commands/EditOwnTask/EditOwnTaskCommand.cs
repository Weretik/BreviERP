using Crm.Application.Features.Tasks.Shared;
using Crm.Domain.Tasks;

namespace Crm.Application.Features.MyDay.Commands.EditOwnTask;

/// <summary>
/// «Редагувати» an own task from a client card (правка 19.12 п.54): a task the signed-in user gave himself; title,
/// description, due time and client. <see cref="EditOwnTaskInput.Version"/> is the loaded one.
/// </summary>
public sealed record EditOwnTaskCommand(int UserId, long Id, EditOwnTaskInput Input) : ICommand<Result<TaskDetailResponse>>;

public sealed record EditOwnTaskInput(int Version, string Title, DateTimeOffset DueAt, string? Description,
    Guid? CustomerPublicId);

public sealed class EditOwnTaskValidator : AbstractValidator<EditOwnTaskCommand>
{
    public EditOwnTaskValidator()
    {
        RuleFor(x => x.UserId).GreaterThan(0).WithMessage("Увійдіть знову.");
        RuleFor(x => x.Id).GreaterThan(0).WithMessage("Оберіть завдання.");
        RuleFor(x => x.Input).NotNull().WithMessage("Заповніть завдання.");
        When(x => x.Input is not null, () =>
        {
            RuleFor(x => x.Input.Version).GreaterThan(0).WithMessage("Оновіть сторінку й спробуйте ще раз.");
            RuleFor(x => x.Input.Title).NotEmpty().WithMessage("Вкажіть назву завдання.")
                .MaximumLength(ManagerTaskLimits.TitleMaxLength)
                .WithMessage($"Назва до {ManagerTaskLimits.TitleMaxLength} символів.");
            RuleFor(x => x.Input.DueAt).NotEqual(default(DateTimeOffset)).WithMessage("Вкажіть строк завдання.");
            RuleFor(x => x.Input.Description).MaximumLength(ManagerTaskLimits.DescriptionMaxLength)
                .WithMessage($"Опис до {ManagerTaskLimits.DescriptionMaxLength} символів.");
            RuleFor(x => x.Input.CustomerPublicId).NotEqual(Guid.Empty).When(x => x.Input.CustomerPublicId is not null)
                .WithMessage("Оберіть клієнта.");
        });
    }
}
