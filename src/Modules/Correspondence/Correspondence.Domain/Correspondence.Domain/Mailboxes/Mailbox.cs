using BuildingBlocks.Domain.Entity;
using BuildingBlocks.Domain.Events;
using BuildingBlocks.Domain.Identifiers.People;
using Correspondence.Domain.Letters.ValueObjects;
using Correspondence.Domain.Mailboxes.Events;
using Correspondence.Domain.Mailboxes.Reading;

namespace Correspondence.Domain.Mailboxes;

/// <summary>
/// A work Gmail its owner connected for reading (MAIL-001 R-10), and how far it is read (R-12): new letters forward
/// from <see cref="RecentUntil"/>, the history backward from <see cref="HistoryCursor"/> to <see cref="HistoryFloor"/>.
/// The Google token is kept encrypted; without it the mailbox is disconnected and its letters stay.
/// </summary>
public sealed class Mailbox : DomainEventSource, IAggregateRoot
{
    public const int OwnerNameMaxLength = 200;
    public const int LastErrorMaxLength = 500;
    public const int HistoryYears = 2;

    /// <summary>One window of the history.</summary>
    public static readonly TimeSpan HistoryWindow = TimeSpan.FromDays(7);

    /// <summary>New letters are read again from this long before where reading stopped.</summary>
    public static readonly TimeSpan RecentOverlap = TimeSpan.FromDays(1);

    /// <summary>New letters are not asked for again sooner than this.</summary>
    public static readonly TimeSpan RecentPause = TimeSpan.FromMinutes(5);

    private Mailbox()
    {
        OwnerName = string.Empty;
        Address = string.Empty;
    }

    private Mailbox(MailboxId id, EmailAddress address, DateTimeOffset now)
    {
        Id = id;
        Address = address.Value;
        OwnerName = string.Empty;
        RecentUntil = now;
        HistoryCursor = now;
        HistoryFloor = now.AddYears(-HistoryYears);
        CreatedAt = now;
    }

    public MailboxId Id { get; private set; }

    /// <summary>The person who signed in to Google; only they see the mailbox's unsorted letters.</summary>
    public UserId OwnerId { get; private set; }
    public string OwnerName { get; private set; }

    /// <summary>The address Google confirmed, lower case; unique.</summary>
    public string Address { get; private set; }
    public string? ProtectedRefreshToken { get; private set; }

    /// <summary>Google refused the token: the owner must connect the mailbox again.</summary>
    public bool NeedsReconnect { get; private set; }
    public DateTimeOffset ConnectedAt { get; private set; }

    /// <summary>New letters are read up to this time.</summary>
    public DateTimeOffset RecentUntil { get; private set; }

    /// <summary>The history is read back to this time.</summary>
    public DateTimeOffset HistoryCursor { get; private set; }
    public DateTimeOffset HistoryFloor { get; private set; }
    public DateTimeOffset? LastRunAt { get; private set; }
    public string? LastError { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public int Version { get; private set; }

    public bool IsConnected => ProtectedRefreshToken is not null;
    public bool IsHistoryComplete => HistoryCursor <= HistoryFloor;

    /// <summary>A mailbox connected for the first time: both ends of reading start now.</summary>
    public static DomainResult<Mailbox> Create(UserId owner, string? ownerName, EmailAddress address,
        string? protectedToken, DateTimeOffset now)
    {
        var mailbox = new Mailbox(MailboxId.New(now), address, now);
        var connected = mailbox.Connect(owner, ownerName, protectedToken, now);
        return connected.IsFailure ? connected.Error! : mailbox;
    }

    /// <summary>
    /// A new consent for this address. Reading continues where it stopped. A mailbox somebody else has connected is
    /// refused; one that was disconnected passes to whoever proved to Google that it is theirs.
    /// </summary>
    public DomainResult Connect(UserId owner, string? ownerName, string? protectedToken, DateTimeOffset now)
    {
        if (owner.Value <= 0) return MailboxErrors.OwnerRequired;
        if (string.IsNullOrWhiteSpace(protectedToken)) return MailboxErrors.TokenRequired;
        if (IsConnected && OwnerId != owner) return MailboxErrors.AddressTaken;

        OwnerId = owner;
        OwnerName = LetterText.Cut(ownerName?.Trim() ?? string.Empty, OwnerNameMaxLength);
        ProtectedRefreshToken = protectedToken;
        NeedsReconnect = false;
        LastError = null;
        ConnectedAt = now;
        Version++;
        Raise(new MailboxRecorded(Id, MailboxChange.Connected, OwnerName));
        return DomainResult.Success();
    }

    /// <summary>Forgets the token; the letters stay. False when it was not connected.</summary>
    public bool Disconnect()
    {
        if (!IsConnected) return false;
        ProtectedRefreshToken = null;
        NeedsReconnect = false;
        LastError = null;
        Version++;
        Raise(new MailboxRecorded(Id, MailboxChange.Disconnected, OwnerName));
        return true;
    }

    /// <summary>What to read next: new letters first, then the history; null when there is nothing to read now.</summary>
    public ReadWindow? NextWindow(DateTimeOffset now)
    {
        if (!IsConnected || NeedsReconnect) return null;
        if (now - RecentUntil >= RecentPause)
            return new ReadWindow(RecentUntil - RecentOverlap, now, ReadWindowKind.Recent);
        if (IsHistoryComplete) return null;
        var from = HistoryCursor - HistoryWindow;
        return new ReadWindow(from > HistoryFloor ? from : HistoryFloor, HistoryCursor, ReadWindowKind.History);
    }

    /// <summary>Moves reading over a window whose letters were all tried.</summary>
    public void Complete(ReadWindow window)
    {
        if (window.Kind == ReadWindowKind.Recent)
        {
            if (window.To > RecentUntil) RecentUntil = window.To;
        }
        else if (window.From < HistoryCursor)
        {
            HistoryCursor = window.From;
        }
    }

    /// <summary>The end of one step: when it ran and why it failed, or no error.</summary>
    public void Finish(DateTimeOffset now, string? error, bool accessLost = false)
    {
        LastRunAt = now;
        LastError = string.IsNullOrWhiteSpace(error) ? null : LetterText.Cut(error.Trim(), LastErrorMaxLength);
        if (accessLost) NeedsReconnect = true;
        Version++;
    }
}
