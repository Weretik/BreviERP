namespace Counterparties.Application.Features.Suppliers.Commands.ResolveSupplierNames;

public sealed class ResolveSupplierNamesValidator : AbstractValidator<ResolveSupplierNamesCommand>
{
    public ResolveSupplierNamesValidator()
    {
        RuleFor(x => x.Names).NotNull().Must(x => x.Count <= 20_000)
            .WithMessage("Забагато рядків в імпорті: до 20000.");
        RuleForEach(x => x.Names).MaximumLength(200)
            .WithMessage("Назва постачальника не може бути довшою за 200 символів.");
    }
}
