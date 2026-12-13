namespace Telephony.Application.Features.Lines.Queries.GetTelephonyStaff;

/// <summary>The staff an internal number can be tied to: active Admin and Manager users (TEL-001 R-09).</summary>
public sealed record GetTelephonyStaffQuery : IQuery<IReadOnlyList<TelephonyStaffDto>>;
