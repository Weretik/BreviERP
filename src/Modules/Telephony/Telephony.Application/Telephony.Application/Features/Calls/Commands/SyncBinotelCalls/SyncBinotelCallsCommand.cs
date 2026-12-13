namespace Telephony.Application.Features.Calls.Commands.SyncBinotelCalls;

/// <summary>
/// One step of «Дзвінки Binotel» (TEL-001 R-04): up to <paramref name="MaxWindows"/> windows of Binotel's call list,
/// the recent period first, then the history backward; one save.
/// </summary>
public sealed record SyncBinotelCallsCommand(int MaxWindows = SyncBinotelCallsCommand.DefaultWindows)
    : ICommand<Result<SyncBinotelCallsResponse>>
{
    public const int DefaultWindows = 30;
    public const int MaxAllowedWindows = 200;
}
