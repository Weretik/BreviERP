using Telephony.Application.Abstractions.Binotel;
using Telephony.Application.Abstractions.People;

namespace Telephony.Application.Features.Calls.Queries.GetCustomerCalls;

/// <summary>
/// The client's contact phones from Counterparties become match keys (last 9 digits, D2); the calls are read without
/// tracking and paged in SQL on the (ExternalKey, StartedAt) index; manager names of the page come from the internal
/// number mappings in one query (R-06, R-07).
/// </summary>
public sealed class GetCustomerCallsHandler(ICustomerPhoneLookup customers, IBinotelSettings settings, ITelephonyDbContext db)
    : IQueryHandler<GetCustomerCallsQuery, Result<CustomerCallsDto>>
{
    public const string CustomerNotFound = "Клієнта не знайдено.";

    public async ValueTask<Result<CustomerCallsDto>> Handle(GetCustomerCallsQuery query,
        CancellationToken cancellationToken)
    {
        var phones = await customers.FindPhonesAsync(query.CustomerId, cancellationToken);
        if (phones is null) return Result.NotFound(CustomerNotFound);

        var connected = settings.ApiConfigured || settings.WebhookConfigured;
        var keys = phones.Select(ExternalPhone.KeyOf).Where(x => x.Length >= ExternalPhone.MinDigits).Distinct().ToList();
        if (keys.Count == 0)
            return Result.Success(new CustomerCallsDto([], query.Page, query.PageSize, 0, connected, false));

        var rows = Filter(db.Calls.AsNoTracking().Where(x => keys.Contains(x.ExternalKey)), query.Kind);
        var total = await rows.CountAsync(cancellationToken);
        var page = await rows.OrderByDescending(x => x.StartedAt).ThenByDescending(x => x.Id)
            .Skip((query.Page - 1) * query.PageSize).Take(query.PageSize)
            .Select(x => new
            {
                x.Id, x.StartedAt, x.Direction, x.Outcome, x.ExternalNumber, x.InternalNumber, x.EmployeeName,
                x.WaitSeconds, x.TalkSeconds
            })
            .ToListAsync(cancellationToken);

        var numbers = page.Select(x => x.InternalNumber).OfType<string>().Distinct().ToList();
        var managers = numbers.Count == 0
            ? new Dictionary<string, string>()
            : await db.InternalLines.AsNoTracking().Where(x => numbers.Contains(x.Number))
                .ToDictionaryAsync(x => x.Number, x => x.StaffName, cancellationToken);

        var items = page.Select(x => new CustomerCallDto(x.Id.Value, x.StartedAt, DirectionName(x.Direction),
                Call.IsMissedCall(x.Direction, x.Outcome), OutcomeName(x.Outcome), x.ExternalNumber, x.InternalNumber,
                (x.InternalNumber is { } number ? managers.GetValueOrDefault(number) : null) ?? x.EmployeeName,
                x.WaitSeconds, x.TalkSeconds, Call.HasRecordingOf(x.Outcome, x.TalkSeconds)))
            .ToArray();
        return Result.Success(new CustomerCallsDto(items, query.Page, query.PageSize, total, connected, true));
    }

    public static string DirectionName(CallDirection direction) =>
        direction == CallDirection.Incoming ? "incoming" : "outgoing";

    public static string OutcomeName(CallOutcome outcome) => outcome switch
    {
        CallOutcome.Answered => "answered",
        CallOutcome.NoAnswer => "noAnswer",
        CallOutcome.Busy => "busy",
        CallOutcome.Failed => "failed",
        CallOutcome.Voicemail => "voicemail",
        _ => "other"
    };

    private static IQueryable<Call> Filter(IQueryable<Call> rows, CallKind kind) => kind switch
    {
        CallKind.Incoming => rows.Where(x => x.Direction == CallDirection.Incoming),
        CallKind.Outgoing => rows.Where(x => x.Direction == CallDirection.Outgoing),
        CallKind.Missed => rows.Where(x => x.Direction == CallDirection.Incoming && x.Outcome != CallOutcome.Answered),
        _ => rows
    };
}
