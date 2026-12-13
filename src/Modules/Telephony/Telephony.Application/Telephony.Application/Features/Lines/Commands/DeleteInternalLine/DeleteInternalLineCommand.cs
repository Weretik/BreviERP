namespace Telephony.Application.Features.Lines.Commands.DeleteInternalLine;

/// <summary>Removes a mapping; calls of the number show Binotel's employee name again (TEL-001 R-09).</summary>
public sealed record DeleteInternalLineCommand(Guid Id) : ICommand<Result>;
