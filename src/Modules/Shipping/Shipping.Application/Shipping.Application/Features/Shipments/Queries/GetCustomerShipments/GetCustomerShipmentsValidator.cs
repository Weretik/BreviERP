namespace Shipping.Application.Features.Shipments.Queries.GetCustomerShipments;

public sealed class GetCustomerShipmentsValidator : AbstractValidator<GetCustomerShipmentsQuery>
{
    public GetCustomerShipmentsValidator()
    {
        RuleFor(x => x.CustomerId).NotEqual(Guid.Empty).WithMessage("Невідомий клієнт.");
        RuleFor(x => x.Filter).IsInEnum().WithMessage("Невідомий фільтр відправок.");
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1).WithMessage("Номер сторінки має бути від 1.");
        RuleFor(x => x.PageSize).InclusiveBetween(1, GetCustomerShipmentsQuery.MaxPageSize)
            .WithMessage($"На сторінці може бути від 1 до {GetCustomerShipmentsQuery.MaxPageSize} відправок.");
    }
}
