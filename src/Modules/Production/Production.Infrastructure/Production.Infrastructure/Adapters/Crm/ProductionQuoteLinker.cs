using Ardalis.Result;
using Crm.Contracts.Quotes;
using Production.Application.Abstractions.Sales;

namespace Production.Infrastructure.Adapters.Crm;

/// <summary>Links the КП of a new order to its client card through Crm (таблиця п.63).</summary>
internal sealed class ProductionQuoteLinker(IQuoteCustomerLinks quotes) : IProductionQuoteLinker
{
    public Task<Result> LinkCustomerAsync(ProductionQuoteReaderActor actor, long quoteId, Guid customerPublicId,
        CancellationToken cancellationToken) =>
        quotes.LinkCustomerAsync(new QuoteReader(actor.UserId, actor.CanSeeAll), quoteId, customerPublicId,
            cancellationToken);
}
