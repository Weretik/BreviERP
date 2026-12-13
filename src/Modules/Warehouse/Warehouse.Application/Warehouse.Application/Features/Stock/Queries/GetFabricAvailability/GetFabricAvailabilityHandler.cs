using Warehouse.Application.Abstractions;
using Warehouse.Application.Features.Stock.Shared.Booking;
using Warehouse.Domain.Stock;

namespace Warehouse.Application.Features.Stock.Queries.GetFabricAvailability;

public sealed class GetFabricAvailabilityHandler(FabricBookingCalculator booking)
    : IQueryHandler<GetFabricAvailabilityQuery, Result<FabricAvailabilityResponse>>
{
    public async ValueTask<Result<FabricAvailabilityResponse>> Handle(GetFabricAvailabilityQuery query,
        CancellationToken cancellationToken)
    {
        var all = (await booking.CalculateAsync(cancellationToken)).Pairs;
        var pairs = query.Pairs.Select(ask => Answer(ask, all)).ToList();
        return Result.Success(new FabricAvailabilityResponse(pairs));
    }

    /// <summary>
    /// The pair of the asked fabric and colour; with no colour (a lining or insulation has none in the model) the
    /// fabric of every colour together. Nothing in the stock answers zero.
    /// </summary>
    private static FabricAvailabilityPairResponse Answer(FabricAvailabilityAsk ask,
        IReadOnlyList<FabricBookingPairResponse> all)
    {
        var code = FabricAliases.Canonical(ask.FabricCode);
        var key = StockColor.Key(ask.Color);
        var found = all.Where(x => FabricAliases.Canonical(x.FabricCode) == code
                                   && (key.Length == 0 || StockColor.Key(x.Color) == key)).ToList();
        return new FabricAvailabilityPairResponse(ask.FabricCode, ask.Color, found.Sum(x => x.Stock),
            found.Sum(x => x.Reserved), found.Sum(x => x.Free));
    }
}
