using BuildingBlocks.Domain.Entity;
using BuildingBlocks.Domain.Events;
using BuildingBlocks.Domain.Identifiers.People;
using Correspondence.Domain.Letters.Enums;
using Correspondence.Domain.Letters.Events;
using Correspondence.Domain.Letters.Parts;
using Correspondence.Domain.Letters.ValueObjects;
using Correspondence.Domain.Mailboxes;

namespace Correspondence.Domain.Letters;

/// <summary>
/// One e-mail letter (MAIL-001), saved once for every mailbox that has it. It keeps its addresses, not its card: cards
/// find letters by address (D2). Only a person's choice of a card, or of none, is stored (<see cref="Placement"/>).
/// </summary>
public sealed class Letter : DomainEventSource, IAggregateRoot
{
    public const int SubjectMaxLength = 500;
    public const int SnippetMaxLength = 300;
    public const int BodyMaxLength = 200_000;
    public const int CorrespondentsMaxLength = 1000;

    private readonly List<LetterAddress> _addresses = [];
    private readonly List<LetterAttachment> _attachments = [];
    private readonly List<LetterCopy> _copies = [];

    private Letter()
    {
        Subject = string.Empty;
        Snippet = string.Empty;
        Body = string.Empty;
        Correspondents = string.Empty;
    }

    private Letter(LetterId id, LetterKey key, DateTimeOffset now) : this()
    {
        Id = id;
        Key = key;
        CreatedAt = now;
    }

    public LetterId Id { get; private set; }
    public LetterKey Key { get; private set; }
    public DateTimeOffset SentAt { get; private set; }
    public LetterDirection Direction { get; private set; }
    public string Subject { get; private set; }
    public string Snippet { get; private set; }

    /// <summary>Plain text, never HTML (D4).</summary>
    public string Body { get; private set; }

    /// <summary>Names and addresses of the counterparts in one text, for search.</summary>
    public string Correspondents { get; private set; }
    public bool HasFiles { get; private set; }

    public LetterPlacement Placement { get; private set; }
    public CustomerId? AttachedCustomerId { get; private set; }
    public LeadId? AttachedLeadId { get; private set; }
    public UserId? PlacedBy { get; private set; }
    public DateTimeOffset? PlacedAt { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public int Version { get; private set; }

    public IReadOnlyCollection<LetterAddress> Addresses => _addresses;
    public IReadOnlyCollection<LetterAttachment> Attachments => _attachments;
    public IReadOnlyCollection<LetterCopy> Copies => _copies;

    /// <summary>A letter seen for the first time, in <paramref name="mailbox"/>.</summary>
    /// <param name="ownAddresses">Addresses of the mailboxes Brevi knows: never a counterpart (R-03).</param>
    public static DomainResult<Letter> Receive(LetterFacts facts, MailboxId mailbox,
        IReadOnlySet<string> ownAddresses, DateTimeOffset now)
    {
        var check = Check(facts);
        if (check.IsFailure) return check.Error!;
        var letter = new Letter(LetterId.New(now), LetterKey.Of(facts.MessageId, mailbox.Value, facts.GmailId), now);
        letter.Apply(facts, ownAddresses);
        letter._copies.Add(new LetterCopy(mailbox, facts.GmailId, isSource: true));
        return letter;
    }

    /// <summary>
    /// The same letter in another mailbox, or once more in the same one. A sent copy knows every recipient, so it
    /// replaces the facts of a received one (R-02). False when this copy is already known.
    /// </summary>
    public DomainResult<bool> AddCopy(LetterFacts facts, MailboxId mailbox, IReadOnlySet<string> ownAddresses)
    {
        var check = Check(facts);
        if (check.IsFailure) return check.Error!;
        if (_copies.Any(x => x.MailboxId == mailbox && x.GmailId == facts.GmailId)) return false;

        var takesOver = facts.IsSent && Direction == LetterDirection.Incoming;
        if (takesOver)
        {
            Apply(facts, ownAddresses);
            foreach (var copy in _copies) copy.SetSource(false);
        }
        else
        {
            // The first copy may be older than the colleague's mailbox: then their address looked like a client's.
            foreach (var address in _addresses.Where(x => ownAddresses.Contains(x.Address))) address.MarkColleague();
            Correspondents = CounterpartNames();
        }

        _copies.Add(new LetterCopy(mailbox, facts.GmailId, takesOver));
        Version++;
        return true;
    }

    /// <summary>Puts the letter into the card the mailbox owner chose; false when it is already there.</summary>
    public bool AttachTo(LetterCard card, string cardName, UserId by, DateTimeOffset now)
    {
        if (Placement == LetterPlacement.Attached && AttachedCustomerId == card.CustomerId && AttachedLeadId == card.LeadId)
            return false;
        Place(LetterPlacement.Attached, card.CustomerId, card.LeadId, by, now);
        Raise(new LetterMoved(Id, LetterMove.Attached, Subject, cardName));
        return true;
    }

    /// <summary>Takes the letter out of «Нерозібрані листи»; false when it is already hidden.</summary>
    public DomainResult<bool> Hide(UserId by, DateTimeOffset now)
    {
        if (Placement == LetterPlacement.Hidden) return false;
        if (Placement == LetterPlacement.Attached) return LetterErrors.AttachedNotHidden;
        Place(LetterPlacement.Hidden, null, null, by, now);
        return true;
    }

    /// <summary>Forgets the person's choice: the letter goes by its addresses again. False when there was none.</summary>
    public bool Return(UserId by, DateTimeOffset now)
    {
        if (Placement == LetterPlacement.ByAddress) return false;
        var wasAttached = Placement == LetterPlacement.Attached;
        Place(LetterPlacement.ByAddress, null, null, by, now);
        if (wasAttached) Raise(new LetterMoved(Id, LetterMove.Returned, Subject, null));
        return true;
    }

    private void Place(LetterPlacement placement, CustomerId? customer, LeadId? lead, UserId by, DateTimeOffset now)
    {
        Placement = placement;
        AttachedCustomerId = customer;
        AttachedLeadId = lead;
        PlacedBy = by;
        PlacedAt = now;
        Version++;
    }

    private static DomainResult Check(LetterFacts facts)
    {
        if (string.IsNullOrWhiteSpace(facts.GmailId) || facts.GmailId.Length > LetterCopy.GmailIdMaxLength)
            return LetterErrors.GmailIdInvalid;
        return facts.SentAt == default ? LetterErrors.SentAtRequired : DomainResult.Success();
    }

    private void Apply(LetterFacts facts, IReadOnlySet<string> ownAddresses)
    {
        var people = facts.Participants
            .Select(x => (x.Role, Address: EmailAddress.Create(x.Address), x.Name))
            .Where(x => x.Address.IsSuccess)
            .Select(x => (x.Role, x.Address.Value.Value, x.Name))
            .DistinctBy(x => (x.Role, x.Value))
            .ToList();
        var isOutgoing = facts.IsSent || people.Any(x => x.Role == ParticipantRole.From && ownAddresses.Contains(x.Value));

        SentAt = facts.SentAt.ToUniversalTime();
        Direction = isOutgoing ? LetterDirection.Outgoing : LetterDirection.Incoming;
        Subject = LetterText.Clean(facts.Subject, SubjectMaxLength);
        Body = LetterText.Clean(facts.Body, BodyMaxLength);
        Snippet = LetterText.Clean(facts.Snippet, SnippetMaxLength);

        _addresses.Clear();
        _addresses.AddRange(people.Select(x => new LetterAddress(x.Role, x.Value, Name(x.Name),
            x.Role == ParticipantRole.From != isOutgoing && !ownAddresses.Contains(x.Value))));
        Correspondents = CounterpartNames();

        _attachments.Clear();
        _attachments.AddRange(facts.Attachments
            .Where(x => x.PartId.Length is > 0 and <= LetterAttachment.PartIdMaxLength)
            .DistinctBy(x => x.PartId)
            .Select(x => new LetterAttachment(x.PartId, FileName(x.FileName), ContentType(x.ContentType),
                Math.Max(0, x.Size), x.IsInline)));
        HasFiles = _attachments.Any(x => !x.IsInline);
    }

    private string CounterpartNames() => LetterText.Cut(string.Join(' ', _addresses.Where(x => x.IsCounterpart)
        .Select(x => $"{x.Name} {x.Address}".Trim()).Distinct()), CorrespondentsMaxLength);

    private static string? Name(string? name) =>
        LetterText.Clean(name, LetterAddress.NameMaxLength) is { Length: > 0 } text ? text : null;

    private static string FileName(string? name) =>
        LetterText.Clean(name, LetterAttachment.FileNameMaxLength) is { Length: > 0 } text ? text : "файл";

    private static string ContentType(string? type) =>
        LetterText.Clean(type) is { Length: > 0 and <= LetterAttachment.ContentTypeMaxLength } text
            ? text.ToLowerInvariant()
            : LetterAttachment.DefaultContentType;
}
