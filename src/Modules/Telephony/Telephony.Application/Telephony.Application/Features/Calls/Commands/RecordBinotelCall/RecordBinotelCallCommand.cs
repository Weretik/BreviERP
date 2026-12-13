namespace Telephony.Application.Features.Calls.Commands.RecordBinotelCall;

/// <summary>A finished call from Binotel's «API CALL COMPLETED» webhook (TEL-001 R-03): added, or refreshed when known.</summary>
public sealed record RecordBinotelCallCommand(CallFacts Call) : ICommand<Result<RecordBinotelCallResponse>>;
