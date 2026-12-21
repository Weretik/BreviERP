using Production.Application.Abstractions.Sales;
using Production.Application.Features.Orders.Shared;

namespace Production.Application.Features.Orders.Commands.CreateProductionOrder;

/// <summary>
/// The client card of a new order (таблиця п.63): it must be an active card, never a typed name; the КП is linked to
/// it when the КП names another card or another text, and only then.
/// </summary>
public sealed class OrderCustomers(IProductionCustomerReader customers, IProductionQuoteLinker quotes)
{
    public async Task<Result<ProductionCustomer>> FindAsync(Guid publicId, CancellationToken cancellationToken) =>
        await customers.FindActiveAsync(publicId, cancellationToken) is { } customer
            ? Result.Success(customer)
            : Result<ProductionCustomer>.Invalid(new ValidationError(nameof(CreateProductionOrderInput.CustomerPublicId),
                OrderMessages.CustomerNotFound));

    public async Task<Result> LinkQuoteAsync(ProductionQuoteReaderActor actor, ProductionQuote quote,
        ProductionCustomer customer, CancellationToken cancellationToken) =>
        quote.CustomerPublicId == customer.PublicId && quote.ClientName == customer.Name
            ? Result.Success()
            : await quotes.LinkCustomerAsync(actor, quote.Id, customer.PublicId, cancellationToken);

    /// <summary>Crm's refusal as the order's result, with the same status and message.</summary>
    public static Result<T> Failure<T>(Result refused) => refused.Status switch
    {
        ResultStatus.Invalid => Result<T>.Invalid(refused.ValidationErrors.ToArray()),
        ResultStatus.NotFound => Result<T>.NotFound(refused.Errors.ToArray()),
        ResultStatus.Conflict => Result<T>.Conflict(refused.Errors.ToArray()),
        ResultStatus.Forbidden => Result<T>.Forbidden(refused.Errors.ToArray()),
        _ => Result<T>.Error(string.Join(" ", refused.Errors)),
    };
}
