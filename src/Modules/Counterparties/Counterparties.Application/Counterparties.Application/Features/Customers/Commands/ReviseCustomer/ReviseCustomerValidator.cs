using Counterparties.Application.Features.Customers.Shared.Inputs;

namespace Counterparties.Application.Features.Customers.Commands.ReviseCustomer;

public sealed class ReviseCustomerValidator : AbstractValidator<ReviseCustomerCommand>
{
    public ReviseCustomerValidator()
    {
        RuleFor(x => x.RequestId).NotEmpty();
        RuleFor(x => x.Actor.UserId).GreaterThan(0);
        RuleFor(x => x.CustomerId).NotEmpty();
        RuleFor(x => x.ExpectedRevision).GreaterThan(0);
        RuleFor(x => x.Input).NotNull();
        When(x => x.Input != null, () =>
        {
            RuleFor(x => x.Input.Kind).Must(x => x is "organization" or "person");
            RuleFor(x => x.Input.DisplayName).NotEmpty().MaximumLength(300);
            RuleFor(x => x.Input.LegalName).MaximumLength(500);
            RuleFor(x => x.Input.TaxIdentity).MaximumLength(80);
            RuleFor(x => x.Input.Profile!).SetValidator(new CustomerProfileInputValidator()).When(x => x.Input.Profile != null);
            RuleFor(x => x.Input.Responsible!.UserId).GreaterThan(0)
                .WithMessage("Оберіть відповідального менеджера зі списку.").When(x => x.Input.Responsible != null);
            RuleFor(x => x.Input.ExternalIdentities).NotNull().Must(x => x is { Count: <= 30 });
            RuleForEach(x => x.Input.ExternalIdentities).NotNull().ChildRules(v =>
            {
                v.RuleFor(x => x.Source).NotEmpty().MaximumLength(80);
                v.RuleFor(x => x.Type).NotEmpty().MaximumLength(80);
                v.RuleFor(x => x.ExternalId).NotEmpty().MaximumLength(200);
            });
        });
    }
}
