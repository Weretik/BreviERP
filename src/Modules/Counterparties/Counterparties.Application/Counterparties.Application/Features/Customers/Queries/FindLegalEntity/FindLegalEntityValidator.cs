namespace Counterparties.Application.Features.Customers.Queries.FindLegalEntity;

public sealed class FindLegalEntityValidator : AbstractValidator<FindLegalEntityQuery>
{
    public FindLegalEntityValidator() =>
        RuleFor(x => x.Id.Value).NotEmpty().WithName("legalEntityId").WithMessage("Оберіть юрособу.");
}
