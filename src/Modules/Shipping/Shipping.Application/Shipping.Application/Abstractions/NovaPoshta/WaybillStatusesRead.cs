namespace Shipping.Application.Abstractions.NovaPoshta;

/// <summary>
/// The statuses Nova Poshta gave, by waybill number, or the Ukrainian reason it could not be asked (no key, network, error
/// answer). A waybill Nova Poshta did not answer about is absent.
/// </summary>
public sealed record WaybillStatusesRead(IReadOnlyDictionary<string, WaybillStatus> Statuses, string? Failure)
{
    public bool IsAvailable => Failure is null;

    public static WaybillStatusesRead Unavailable(string failure) => new(new Dictionary<string, WaybillStatus>(), failure);
}
