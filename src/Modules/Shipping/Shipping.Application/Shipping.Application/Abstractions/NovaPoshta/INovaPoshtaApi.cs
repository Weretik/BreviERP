namespace Shipping.Application.Abstractions.NovaPoshta;

/// <summary>Nova Poshta API 2.0, read only (SHP-001 R-06): the statuses of up to <see cref="MaxWaybills"/> waybills.</summary>
public interface INovaPoshtaApi
{
    const int MaxWaybills = 100;

    Task<WaybillStatusesRead> GetStatusesAsync(IReadOnlyList<WaybillQuery> waybills, CancellationToken cancellationToken);
}
