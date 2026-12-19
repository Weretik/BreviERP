namespace Shipping.Application.Abstractions.NovaPoshta;

/// <summary>
/// One waybill to ask Nova Poshta about, with the recipient's phone: without a phone Nova Poshta gives only a short status
/// (SHP-001 R-06).
/// </summary>
public sealed record WaybillQuery(string Number, string? Phone);
