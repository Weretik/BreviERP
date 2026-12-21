using Crm.Application.Features.Quotes.Commands.LinkQuoteCustomer;
using Crm.Application.Features.Quotes.Shared.Access;
using Crm.Contracts.Quotes;
using Mediator;

namespace Crm.Infrastructure.Contracts.Quotes;

/// <summary>Links a КП to a client card for Production through the Crm command, under the reader's access rule.</summary>
internal sealed class QuoteCustomerLinks(ISender sender) : IQuoteCustomerLinks
{
    public async Task<Ardalis.Result.Result> LinkCustomerAsync(QuoteReader reader, long quoteId, Guid customerPublicId,
        CancellationToken cancellationToken) =>
        await sender.Send(new LinkQuoteCustomerCommand(new QuoteActor(reader.UserId, reader.CanSeeAll), quoteId,
            customerPublicId), cancellationToken);
}
