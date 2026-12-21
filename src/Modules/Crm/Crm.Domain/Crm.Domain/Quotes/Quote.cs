using BuildingBlocks.Domain;
using BuildingBlocks.Domain.Identifiers.Orders;
using BuildingBlocks.Domain.Identifiers.People;
using BuildingBlocks.Domain.Entity;
using BuildingBlocks.Domain.Results;
using Crm.Domain.Quotes.Enums;
using Crm.Domain.Quotes.Errors;
using Crm.Domain.Quotes.Items;
using Crm.Domain.Quotes.ValueObjects;

namespace Crm.Domain.Quotes;

/// <summary>
/// A commercial proposal (КП). The author never changes; the responsible person sees and edits it (R-01, R-02).
/// <see cref="Version"/> grows with every change and guards against stale saves (R-12). Every history line a person
/// adds is also raised as <see cref="QuoteRecorded"/> for «Журнал дій» (ACT-001).
/// </summary>
public sealed class Quote : DomainEventSource, IAggregateRoot
{
    private readonly List<QuoteItem> _items = [];
    private readonly List<QuoteEvent> _newEvents = [];

    /// <summary>The fields before the first change of this command, for the changed fields of «Журнал дій».</summary>
    private QuoteSnapshot? _before;

    private Quote() { }

    /// <summary>A new draft; the author is also responsible.</summary>
    public static DomainResult<Quote> Create(QuoteNumber number, QuoteKind kind, QuotePerson author, QuoteHeader header,
        IEnumerable<QuoteItem> items, DateTimeOffset now, RequestKey? request = null)
    {
        var valid = CheckHeader(header);
        if (valid.IsFailure) return valid.Error!;
        var quote = new Quote(number, kind, author, header, items, now) { CreateRequestId = request?.Id, CreateRequestHash = request?.Hash };
        quote.RaiseRecorded(QuoteEventKind.Created, null);
        return quote;
    }

    private Quote(QuoteNumber number, QuoteKind kind, QuotePerson author, QuoteHeader header,
        IEnumerable<QuoteItem> items, DateTimeOffset now)
    {
        Number = number.ToString();
        NumberYear = number.Year;
        NumberMonth = number.Month;
        NumberSequence = number.Sequence;
        Kind = kind;
        Status = QuoteStatus.Draft;
        AuthorUserId = author.UserId;
        AuthorName = author.Name;
        ResponsibleUserId = author.UserId;
        ResponsibleName = author.Name;
        CreatedAt = now;
        UpdatedAt = now;
        Version = 1;
        ApplyHeader(header);
        _items.AddRange(items);
        AddHistory(QuoteEventKind.Created, author, null, now);
    }

    public QuoteId Id { get; private set; }
    public string Number { get; private set; } = null!;
    public int NumberYear { get; private set; }
    public int NumberMonth { get; private set; }
    public int NumberSequence { get; private set; }
    public QuoteKind Kind { get; private set; }
    public QuoteStatus Status { get; private set; }

    /// <summary>«Внутрішня назва клієнта / запиту»; only staff see it.</summary>
    public string InternalName { get; private set; } = null!;

    /// <summary>A Crm customer (KeepinCRM client); set together with <see cref="CustomerPublicId"/>.</summary>
    public CustomerId? CustomerId { get; private set; }

    /// <summary>The same customer's public id: the client card lists its КП by it (CARD-001 R-02).</summary>
    public Guid? CustomerPublicId { get; private set; }

    /// <summary>The linked customer, or null for a КП typed by hand.</summary>
    public QuoteCustomer? Customer =>
        CustomerId is { } id && CustomerPublicId is { } publicId ? new QuoteCustomer(id, publicId) : null;

    public string? RecipientName { get; private set; }
    public string? CompanyName { get; private set; }
    public string? ClientComment { get; private set; }
    public string? ManagerNote { get; private set; }
    public UserId AuthorUserId { get; private set; }
    public string AuthorName { get; private set; } = null!;
    public UserId ResponsibleUserId { get; private set; }
    public string ResponsibleName { get; private set; } = null!;
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }

    /// <summary>Pages of a «КП для знайомства»; null for a КП «під запит» (R-16).</summary>
    public QuoteIntroLayout? IntroLayout { get; private set; }

    /// <summary>Where the introduction is going to be sent (R-17).</summary>
    public string? RecipientEmail { get; private set; }

    /// <summary>The letter variant chosen for the introduction (R-17, R-18).</summary>
    public string? LetterName { get; private set; }

    /// <summary>The letter subject changed for this КП only; null keeps the variant's subject.</summary>
    public string? LetterSubject { get; private set; }

    /// <summary>The letter text changed for this КП only; null keeps the variant's text.</summary>
    public string? LetterBody { get; private set; }

    /// <summary>The introduction fields together; null for a КП «під запит».</summary>
    public QuoteIntroduction? Introduction =>
        IntroLayout is { } layout
            ? new QuoteIntroduction(layout, RecipientEmail, LetterName, LetterSubject, LetterBody)
            : null;

    /// <summary>When the КП was last sent by Gmail (R-15); null for a draft.</summary>
    public DateTimeOffset? LastSentAt { get; private set; }

    /// <summary>
    /// When the КП was moved to the removed «Архів» (R-23). Such a КП is no longer listed; the Director deletes it,
    /// or it returns to the list when a production order keeps it. Null for every other КП.
    /// </summary>
    public DateTimeOffset? ArchivedAt { get; private set; }

    public string? ArchivedByName { get; private set; }

    public bool IsLegacyArchived => ArchivedAt is not null;

    public int Version { get; private set; }

    /// <summary>The create or copy attempt; a repeat with the same id returns this КП (unique).</summary>
    public Guid? CreateRequestId { get; private init; }
    /// <summary>Hash of what the create request asked for; a repeat with other data answers 409.</summary>
    public string? CreateRequestHash { get; private init; }

    public IReadOnlyList<QuoteItem> Items => _items;

    /// <summary>History lines added in this change; saved ones are read by a separate query.</summary>
    /// <summary>
    /// History lines this change adds. The saved «Історія змін» is its own records (read through <c>QuoteEvents</c>)
    /// and is never loaded with the КП, because it grows with every edit.
    /// </summary>
    public IReadOnlyList<QuoteEvent> NewEvents => _newEvents;

    /// <summary>
    /// «Копіювати КП» (R-24): a new draft with the same header, introduction and items with their saved prices. The
    /// person who copies becomes its author and responsible.
    /// </summary>
    public Quote CopyAs(QuoteNumber number, QuotePerson author, DateTimeOffset now, RequestKey? request = null)
    {
        var copy = new Quote(number, Kind, author,
            new QuoteHeader(InternalName, Customer, RecipientName, CompanyName, ClientComment, ManagerNote),
            _items.OrderBy(x => x.Position).Select(x => x.Copy()), now) { CreateRequestId = request?.Id, CreateRequestHash = request?.Hash };
        if (Introduction is { } introduction) copy.ApplyIntroduction(introduction);
        copy._newEvents.Clear(); // the copy starts its history with «Копія КП N» instead of «Створено»
        copy.Record(QuoteEventKind.Copied, author, $"Копія КП {Number}", now);
        return copy;
    }

    /// <summary>
    /// A КП transferred from the old calculator (R-25): its number, people, dates, status and items as they were there,
    /// with its history: created, the given lines (letters, transfers) and the import line with <paramref name="note"/>.
    /// </summary>
    public static DomainResult<Quote> Import(QuoteImportedState state, QuoteHeader header, IEnumerable<QuoteItem> items,
        QuoteIntroduction? introduction, IEnumerable<QuoteImportedEvent> events, QuotePerson importedBy, string note,
        DateTimeOffset now)
    {
        var valid = CheckHeader(header);
        if (valid.IsFailure) return valid.Error!;
        var quote = new Quote(state.Number, state.Kind, state.Author, header, items, state.CreatedAt)
        {
            ResponsibleUserId = state.Responsible.UserId,
            ResponsibleName = state.Responsible.Name,
            UpdatedAt = state.UpdatedAt,
        };
        if (introduction is not null) quote.ApplyIntroduction(introduction);
        if (state.Sent)
        {
            quote.Status = QuoteStatus.Sent;
            quote.LastSentAt = state.LastSentAt ?? state.UpdatedAt;
        }

        foreach (var line in events) quote.AddHistory(line.Kind, line.Actor, line.Details, line.At);
        quote.AddHistory(QuoteEventKind.Imported, importedBy, note, now);
        return quote;
    }

    /// <summary>Adds a history line and raises it for «Журнал дій»; the caller records what the change was.</summary>
    public void Record(QuoteEventKind kind, QuotePerson actor, string? details, DateTimeOffset at)
    {
        AddHistory(kind, actor, details, at);
        RaiseRecorded(kind, details);
    }

    /// <summary>«Видалити КП»: the last event of the КП, raised before the handler removes it.</summary>
    public void MarkDeleted() => Raise(new QuoteDeleted(Id.Value, Number, InternalName));

    /// <summary>The fields «Журнал дій» compares.</summary>
    public QuoteSnapshot Snapshot() => new(InternalName, CustomerPublicId, RecipientName, CompanyName, ClientComment,
        ManagerNote, _items.Count, IntroLayout, RecipientEmail, LetterName, LetterSubject, LetterBody);

    private void AddHistory(QuoteEventKind kind, QuotePerson actor, string? details, DateTimeOffset at) =>
        _newEvents.Add(new QuoteEvent(kind, actor, details, at));

    private void RaiseRecorded(QuoteEventKind kind, string? details)
    {
        Raise(new QuoteRecorded(this, kind, details, _before, Snapshot()));
        _before = null;
    }

    private void Remember() => _before ??= Snapshot();

    /// <summary>A КП of the removed «Архів» that a production order keeps returns to the list (R-23).</summary>
    public void ReturnFromLegacyArchive(QuotePerson person, DateTimeOffset now)
    {
        if (!IsLegacyArchived) return;
        ArchivedAt = null;
        ArchivedByName = null;
        Touch(now);
        Record(QuoteEventKind.Restored, person, null, now);
    }

    /// <summary>Replaces the header and the whole item list in one change.</summary>
    public DomainResult Update(QuoteHeader header, IEnumerable<QuoteItem> items, DateTimeOffset now)
    {
        var valid = CheckHeader(header);
        if (valid.IsFailure) return valid;
        Remember();
        ApplyHeader(header);
        _items.Clear();
        _items.AddRange(items);
        Touch(now);
        return DomainResult.Success();
    }

    /// <summary>
    /// A production order made from this КП picked a client card (таблиця п.63): the КП takes the same card and its name
    /// as the client and the company; the recipient, items, prices and quantities stay. False when it already names them.
    /// </summary>
    public bool LinkCustomer(QuoteCustomer customer, string customerName, QuotePerson by, DateTimeOffset now)
    {
        var name = customerName.Trim();
        if (name.Length > QuoteLimits.NameMaxLength) name = name[..QuoteLimits.NameMaxLength].TrimEnd();
        if (Customer == customer && InternalName == name && CompanyName == name) return false;
        Remember();
        var before = CompanyName ?? InternalName;
        CustomerId = customer.Id;
        CustomerPublicId = customer.PublicId;
        InternalName = name;
        CompanyName = name;
        Touch(now);
        Record(QuoteEventKind.Saved, by, $"Клієнт із завдання в цех: {before} → {name}", now);
        return true;
    }

    /// <summary>Appends one item after the others («Додати в КП»).</summary>
    public DomainResult AddItem(QuoteItem item, DateTimeOffset now)
    {
        if (_items.Count >= QuoteLimits.MaxItems) return QuoteErrors.TooManyItems();
        Remember();
        _items.Add(item);
        Touch(now);
        return DomainResult.Success();
    }

    /// <summary>The fields only an introduction has; the caller replaces the header and items in the same change.</summary>
    public DomainResult SetIntroduction(QuoteIntroduction introduction)
    {
        if (Kind != QuoteKind.Introduction) return QuoteErrors.NotIntroduction();
        Remember();
        ApplyIntroduction(introduction);
        return DomainResult.Success();
    }

    private void ApplyIntroduction(QuoteIntroduction introduction)
    {
        IntroLayout = introduction.Layout;
        RecipientEmail = QuoteText.Normalize(introduction.RecipientEmail)?.ToLowerInvariant();
        LetterName = QuoteText.Normalize(introduction.LetterName);
        LetterSubject = QuoteText.Normalize(introduction.LetterSubject);
        LetterBody = QuoteText.Normalize(introduction.LetterBody);
    }

    public void AssignResponsible(QuotePerson person, QuotePerson by, DateTimeOffset now)
    {
        var before = ResponsibleName;
        ResponsibleUserId = person.UserId;
        ResponsibleName = person.Name;
        Touch(now);
        Record(QuoteEventKind.ResponsibleChanged, by, $"{before} → {person.Name}", now);
    }

    /// <summary>Gmail accepted the letter: the КП is sent. It can still be edited and sent again.</summary>
    public void MarkSent(DateTimeOffset now)
    {
        Status = QuoteStatus.Sent;
        LastSentAt = now;
        Touch(now);
    }

    public void Touch(DateTimeOffset now)
    {
        UpdatedAt = now;
        Version++;
    }

    private static DomainResult CheckHeader(QuoteHeader header) =>
        DomainResult.Ensure(!string.IsNullOrWhiteSpace(header.InternalName), QuoteErrors.InternalNameRequired);

    private void ApplyHeader(QuoteHeader header)
    {
        InternalName = header.InternalName.Trim();
        CustomerId = header.Customer?.Id;
        CustomerPublicId = header.Customer?.PublicId;
        RecipientName = QuoteText.Normalize(header.RecipientName);
        CompanyName = QuoteText.Normalize(header.CompanyName);
        ClientComment = QuoteText.Normalize(header.ClientComment);
        ManagerNote = QuoteText.Normalize(header.ManagerNote);
    }
}

/// <summary>
/// The layout, recipient address and letter of a «КП для знайомства» (R-16, R-17). The subject and text, when set,
/// replace the chosen variant's for this КП only.
/// </summary>
public sealed record QuoteIntroduction(
    QuoteIntroLayout Layout,
    string? RecipientEmail,
    string? LetterName,
    string? LetterSubject = null,
    string? LetterBody = null)
{
    public IReadOnlyList<QuoteIntroSeason> Pages => Layout switch
    {
        QuoteIntroLayout.Summer => [QuoteIntroSeason.Summer],
        QuoteIntroLayout.Winter => [QuoteIntroSeason.Winter],
        _ => [QuoteIntroSeason.Summer, QuoteIntroSeason.Winter],
    };
}

/// <summary>Who and when of a КП from the old calculator (R-25).</summary>
public sealed record QuoteImportedState(
    QuoteNumber Number,
    QuoteKind Kind,
    QuotePerson Author,
    QuotePerson Responsible,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    bool Sent,
    DateTimeOffset? LastSentAt);

/// <summary>A history line of a КП from the old calculator: a letter or a transfer.</summary>
public sealed record QuoteImportedEvent(QuoteEventKind Kind, QuotePerson Actor, string? Details, DateTimeOffset At);

/// <summary>The fields above the items (R-04).</summary>
public sealed record QuoteHeader(
    string InternalName,
    QuoteCustomer? Customer,
    string? RecipientName,
    string? CompanyName,
    string? ClientComment,
    string? ManagerNote);
