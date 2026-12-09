namespace Crm.Application.Features.Tasks.Commands.ImportTasksFromKeepinCrm;

public sealed class ImportTasksFromKeepinCrmValidator : AbstractValidator<ImportTasksFromKeepinCrmCommand>
{
    public ImportTasksFromKeepinCrmValidator() =>
        RuleFor(x => x.UserId).GreaterThan(0).WithMessage("Не вдалося визначити користувача.");
}
