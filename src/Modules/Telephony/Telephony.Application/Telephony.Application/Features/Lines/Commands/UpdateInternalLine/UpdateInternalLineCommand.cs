namespace Telephony.Application.Features.Lines.Commands.UpdateInternalLine;

/// <summary>Ties an existing internal number to another staff member (TEL-001 R-09).</summary>
public sealed record UpdateInternalLineCommand(Guid Id, int StaffUserId) : ICommand<Result>;
