using Correspondence.Application.Abstractions.Gmail;

namespace Correspondence.Application.Features.Mailboxes.Queries.GetMyMailbox;

public sealed class GetMyMailboxHandler(ICorrespondenceDbContext db, IGmailConsent consent)
    : IQueryHandler<GetMyMailboxQuery, Result<MyMailboxDto>>
{
    public async ValueTask<Result<MyMailboxDto>> Handle(GetMyMailboxQuery query, CancellationToken cancellationToken)
    {
        var owner = new UserId(query.UserId);
        var mailbox = await db.Mailboxes.AsNoTracking()
            .Where(x => x.OwnerId == owner && x.ProtectedRefreshToken != null)
            .Select(x => new MyMailboxDto(consent.IsConfigured, x.Address, x.NeedsReconnect, x.HistoryCursor,
                x.HistoryCursor <= x.HistoryFloor, x.LastRunAt, x.LastError))
            .SingleOrDefaultAsync(cancellationToken);
        return Result.Success(mailbox ?? MyMailboxDto.None(consent.IsConfigured));
    }
}
