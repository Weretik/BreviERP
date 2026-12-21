namespace Production.Application.Abstractions.Sales;

/// <summary>
/// Links the КП of a new order to the client card chosen in the order (таблиця п.63), so the КП and the order name the
/// same client; implemented over Crm.Contracts. Items, prices and quantities of the КП stay as they are.
/// </summary>
public interface IProductionQuoteLinker
{
    /// <returns>Success, or why Crm refused: the КП is not the person's, was changed, or the card is not active.</returns>
    Task<Result> LinkCustomerAsync(ProductionQuoteReaderActor actor, long quoteId, Guid customerPublicId,
        CancellationToken cancellationToken);
}
