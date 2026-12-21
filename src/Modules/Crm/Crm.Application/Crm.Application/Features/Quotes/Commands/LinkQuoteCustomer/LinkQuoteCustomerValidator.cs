namespace Crm.Application.Features.Quotes.Commands.LinkQuoteCustomer;

public sealed class LinkQuoteCustomerValidator : AbstractValidator<LinkQuoteCustomerCommand>
{
    public LinkQuoteCustomerValidator()
    {
        RuleFor(x => x.Actor).NotNull();
        RuleFor(x => x.QuoteId).GreaterThan(0);
        RuleFor(x => x.CustomerPublicId).NotEmpty().WithMessage("Оберіть клієнта зі списку контрагентів.");
    }
}
