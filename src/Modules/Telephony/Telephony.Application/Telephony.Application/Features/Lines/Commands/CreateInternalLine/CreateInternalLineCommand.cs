namespace Telephony.Application.Features.Lines.Commands.CreateInternalLine;

/// <summary>Ties an internal number of Binotel to a staff member (TEL-001 R-09).</summary>
public sealed record CreateInternalLineCommand(string Number, int StaffUserId) : ICommand<Result<CreateInternalLineResponse>>;
