using Ardalis.Result;

namespace Crm.Contracts.Quotes;

/// <summary>
/// Links a КП to a client card of «Контрагенти» for another module (таблиця п.63): a production order made from the КП
/// picks the card, and the КП takes the same card and its name, so both name one client. Items, prices and quantities
/// stay as they are; the КП history gets a «Збережено» line.
/// </summary>
public interface IQuoteCustomerLinks
{
    /// <returns>
    /// Success (also when the КП already names that card); NotFound for a КП the reader may not see; Invalid for a card
    /// that is not active; Conflict when the КП was changed at the same moment.
    /// </returns>
    Task<Result> LinkCustomerAsync(QuoteReader reader, long quoteId, Guid customerPublicId,
        CancellationToken cancellationToken);
}
