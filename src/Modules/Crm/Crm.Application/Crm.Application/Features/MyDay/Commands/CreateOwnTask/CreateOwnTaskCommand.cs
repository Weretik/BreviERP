using Crm.Application.Features.Tasks.Shared;
using Crm.Domain.Tasks;

namespace Crm.Application.Features.MyDay.Commands.CreateOwnTask;

/// <summary>
/// «Моє завдання» of «Мій день» (LEAD-001 R-18) and «Додати завдання» of a client card (правка 19.12 п.54): a task the
/// signed-in user gives himself, about the client when <see cref="CreateOwnTaskInput.CustomerPublicId"/> is set, or about
/// the lead of «Поставити завдання» (правка 74) when <see cref="CreateOwnTaskInput.LeadId"/> is.
/// </summary>
public sealed record CreateOwnTaskCommand(int UserId, CreateOwnTaskInput Input) : ICommand<Result<TaskDetailResponse>>;

public sealed record CreateOwnTaskInput(string Title, DateTimeOffset DueAt, string? Description,
    Guid? CustomerPublicId = null, long? LeadId = null);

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
            RuleFor(x => x.Input.CustomerPublicId).NotEqual(Guid.Empty).When(x => x.Input.CustomerPublicId is not null)
                .WithMessage("Оберіть клієнта.");
            RuleFor(x => x.Input.LeadId).GreaterThan(0).When(x => x.Input.LeadId is not null)
                .WithMessage("Оберіть ліда.");
        });
    }
}
