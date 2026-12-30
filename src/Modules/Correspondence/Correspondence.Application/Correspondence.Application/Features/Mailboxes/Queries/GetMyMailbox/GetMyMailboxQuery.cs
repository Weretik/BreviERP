namespace Correspondence.Application.Features.Mailboxes.Queries.GetMyMailbox;

/// <summary>The person's own mailbox and how far it is read (MAIL-001 R-10, R-12).</summary>
public sealed record GetMyMailboxQuery(int UserId) : IQuery<Result<MyMailboxDto>>;

/// <param name="Configured">The server can read mail; false means nobody can connect yet (D7).</param>
/// <param name="Address">The connected address; null when none is connected.</param>
/// <param name="NeedsReconnect">Google refused the consent: connect again.</param>
/// <param name="HistoryReachedAt">Older letters are read back to this time.</param>
/// <param name="LastError">Why the last reading failed.</param>
public sealed record MyMailboxDto(bool Configured, string? Address, bool NeedsReconnect, DateTimeOffset? HistoryReachedAt,
    bool HistoryComplete, DateTimeOffset? LastRunAt, string? LastError)
{
    public static MyMailboxDto None(bool configured) => new(configured, null, false, null, false, null, null);
}

public sealed class GetMyMailboxValidator : AbstractValidator<GetMyMailboxQuery>
{
    public GetMyMailboxValidator() => RuleFor(x => x.UserId).GreaterThan(0).WithMessage("Невідомий користувач.");
}
