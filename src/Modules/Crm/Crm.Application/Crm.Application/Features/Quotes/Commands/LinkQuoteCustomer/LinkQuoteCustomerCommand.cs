using Crm.Application.Features.Quotes.Shared.Access;

namespace Crm.Application.Features.Quotes.Commands.LinkQuoteCustomer;

/// <summary>
/// A production order made from the КП picked this client card (таблиця п.63); asked by Production through
/// <c>IQuoteCustomerLinks</c>, never by the Admin directly.
/// </summary>
public sealed record LinkQuoteCustomerCommand(QuoteActor Actor, long QuoteId, Guid CustomerPublicId) : ICommand<Result>;
