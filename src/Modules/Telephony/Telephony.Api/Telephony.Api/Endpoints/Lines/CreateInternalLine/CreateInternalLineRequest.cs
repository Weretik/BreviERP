namespace Telephony.Api.Endpoints.Lines.CreateInternalLine;

/// <param name="Number">The internal number of Binotel, 1–10 digits.</param>
/// <param name="StaffUserId">The Brevi user who answers on it.</param>
public sealed record CreateInternalLineRequest(string Number, int StaffUserId);
