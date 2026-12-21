using Crm.Application.Abstractions.Customers;
using Crm.Application.Abstractions.Quotes;
using Crm.Application.Features.Quotes.Shared.Access;
using Crm.Application.Features.Quotes.Shared.Persistence;

namespace Crm.Application.Features.Quotes.Commands.LinkQuoteCustomer;

/// <summary>The КП takes the client card of its production order through the root; a stale save is 409.</summary>
public sealed class LinkQuoteCustomerHandler(IQuoteStore store, ICrmCustomerReader customers, IQuoteStaffReader staff,
    TimeProvider clock) : ICommandHandler<LinkQuoteCustomerCommand, Result>
{
    public async ValueTask<Result> Handle(LinkQuoteCustomerCommand command, CancellationToken cancellationToken)
    {
        var quote = await store.LoadAsync(command.QuoteId, cancellationToken);
        if (quote is null || !command.Actor.CanAccess(quote)) return Result.NotFound(QuoteMessages.NotFound);

        var customer = await customers.FindActiveAsync(command.CustomerPublicId, cancellationToken);
        if (customer is null)
            return Result.Invalid(new ValidationError("customerPublicId", QuoteMessages.CustomerNotFound));

        var person = await staff.PersonAsync(command.Actor, cancellationToken);
        if (person is null) return Result.Forbidden(QuoteMessages.ActorUnknown);

        if (!quote.LinkCustomer(customer.Ids, customer.Name, person, clock.GetUtcNow())) return Result.Success();
        try
        {
            await store.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Result.Conflict(QuoteMessages.Stale);
        }

        return Result.Success();
    }
}
