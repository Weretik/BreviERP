namespace Telephony.Api.Endpoints.Lines.UpdateInternalLine;

/// <param name="StaffUserId">The Brevi user who answers on the number now.</param>
public sealed record UpdateInternalLineRequest(int StaffUserId);
