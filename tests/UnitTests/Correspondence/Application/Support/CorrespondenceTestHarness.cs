using Ardalis.Result;
using Correspondence.Application.Abstractions.Cards;
using Correspondence.Application.Abstractions.Gmail;
using Correspondence.Application.Features.Letters.Commands.AttachLetter;
using Correspondence.Application.Features.Letters.Commands.HideLetters;
using Correspondence.Application.Features.Letters.Commands.ReturnLetters;
using Correspondence.Application.Features.Letters.Commands.SyncMailboxLetters;
using Correspondence.Application.Features.Letters.Queries.GetCardLetter;
using Correspondence.Application.Features.Letters.Queries.GetCardLetterFile;
using Correspondence.Application.Features.Letters.Queries.GetCardLetters;
using Correspondence.Application.Features.Letters.Queries.GetUnsortedLetter;
using Correspondence.Application.Features.Letters.Queries.GetUnsortedLetters;
using Correspondence.Application.Features.Letters.Shared;
using Correspondence.Application.Features.Letters.Shared.Cards;
using Correspondence.Application.Features.Letters.Shared.Dtos;
using Correspondence.Application.Features.Mailboxes.Commands.CompleteMailboxConnect;
using Correspondence.Application.Features.Mailboxes.Commands.DisconnectMailbox;
using Correspondence.Application.Features.Mailboxes.Queries.GetMyMailbox;
using Correspondence.Domain.Letters.Enums;
using Correspondence.Infrastructure.Persistence;
using Correspondence.Infrastructure.Persistence.Repositories;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using UnitTests.TestSupport;

namespace UnitTests.Correspondence.Application.Support;

/// <summary>
/// «Листування» on SQLite in memory with a fake clock, Google, clients and leads. Every call has its own context, as
/// every request does. Вадим is user 7 with token «vadym», Анастасія user 8 with token «nastia».
/// </summary>
internal sealed class CorrespondenceTestHarness : IDisposable
{
    public const int Vadym = 7;
    public const int Nastia = 8;
    public static readonly DateTimeOffset Now = new(2026, 12, 30, 10, 0, 0, TimeSpan.Zero);
    public static readonly CardReader Admin = new(1, true);

    private readonly SqliteConnection _connection;

    public CorrespondenceTestHarness()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();
        using var db = NewContext();
        db.Database.EnsureCreated();
    }

    public FakeTimeProvider Time { get; } = new(Now);
    public FakeGmail Gmail { get; } = new();
    public FakeConsent Consent { get; } = new();
    public FakeProtector Protector { get; } = new();
    public FakeCustomerCards Customers { get; } = new();
    public FakeLeadCards Leads { get; } = new();

    public CorrespondenceDbContext NewContext() =>
        new(new DbContextOptionsBuilder<CorrespondenceDbContext>().UseSqlite(_connection)
            .ReplaceService<IModelCustomizer, SqliteInstantsCustomizer>().Options);

    /// <summary>Google sends the browser back with a consent for this address.</summary>
    public async Task<string> ConnectAsync(int userId = Vadym, string address = "vadym@brevi.test", string token = "vadym",
        int? signedIn = null)
    {
        Consent.Grant = GmailRead.Ok(new GmailGrant(address, token));
        return await ReturnAsync(new CompleteMailboxConnectCommand("code",
            Protector.ProtectState(new(userId, userId == Vadym ? "Вадим" : "Анастасія"), TimeSpan.FromMinutes(15)), null,
            signedIn ?? userId));
    }

    public async Task<string> ReturnAsync(CompleteMailboxConnectCommand command)
    {
        await using var db = NewContext();
        return (await new CompleteMailboxConnectHandler(Consent, Protector, new MailboxRepository(db), db, Time,
            NullLogger<CompleteMailboxConnectHandler>.Instance).Handle(command, CancellationToken.None)).Value;
    }

    public async Task<Result<SyncMailboxLettersResponse>> StepAsync(int maxLetters = 50, params Guid[] skip)
    {
        await using var db = NewContext();
        var (letters, mailboxes) = (new LetterRepository(db), new MailboxRepository(db));
        return await new SyncMailboxLettersHandler(Consent, Gmail, Protector, mailboxes, new LetterIntake(letters, mailboxes),
                db, Time, NullLogger<SyncMailboxLettersHandler>.Instance)
            .Handle(new SyncMailboxLettersCommand(skip, maxLetters), CancellationToken.None);
    }

    /// <summary>A whole run of the task: steps until no mailbox is left; the sum of letters added.</summary>
    public async Task<int> SyncAsync()
    {
        var done = new List<Guid>();
        var added = 0;
        while ((await StepAsync(50, [.. done])).Value is { MailboxId: { } mailbox } step)
        {
            added += step.Added;
            if (step.Finished) done.Add(mailbox);
        }

        return added;
    }

    public Task<Result<CardLettersDto>> CustomerLettersAsync(TestClient client, CardReader? reader = null,
        LetterDirection? direction = null) => CardAsync(new CardTarget(client.PublicId, null), reader, direction);

    public Task<Result<CardLettersDto>> LeadLettersAsync(LeadCard lead) => CardAsync(new CardTarget(null, lead.Id.Value));

    public async Task<Result<LetterDto>> OpenAsync(Guid id, CardTarget card, CardReader? reader = null)
    {
        await using var db = NewContext();
        return await new GetCardLetterHandler(Cards(db), db)
            .Handle(new GetCardLetterQuery(id, card, reader ?? Admin), CancellationToken.None);
    }

    public async Task<Result<LetterFile>> FileAsync(Guid id, string partId, CardTarget card, CardReader? reader = null)
    {
        await using var db = NewContext();
        return await new GetCardLetterFileHandler(Cards(db), new LetterFiles(db, Gmail, Protector))
            .Handle(new GetCardLetterFileQuery(id, partId, card, reader ?? Admin), CancellationToken.None);
    }

    public async Task<UnsortedLettersDto> UnsortedAsync(int owner = Vadym, bool hidden = false)
    {
        await using var db = NewContext();
        return (await new GetUnsortedLettersHandler(new OwnLetters(db, Resolver()), db)
            .Handle(new GetUnsortedLettersQuery(owner, hidden), CancellationToken.None)).Value;
    }

    public async Task<Result<LetterDto>> OpenUnsortedAsync(Guid id, int owner)
    {
        await using var db = NewContext();
        return await new GetUnsortedLetterHandler(new OwnLetters(db, Resolver()), db)
            .Handle(new GetUnsortedLetterQuery(id, owner), CancellationToken.None);
    }

    public async Task<Result> AttachAsync(Guid id, CardTarget card, int owner = Vadym)
    {
        await using var db = NewContext();
        return await new AttachLetterHandler(new LetterRepository(db), Customers, Leads, db, Time)
            .Handle(new AttachLetterCommand(id, card, owner), CancellationToken.None);
    }

    public async Task<Result> HideAsync(int owner, params Guid[] ids)
    {
        await using var db = NewContext();
        return await new HideLettersHandler(new LetterRepository(db), db, Time)
            .Handle(new HideLettersCommand(ids, owner), CancellationToken.None);
    }

    public async Task<Result> ReturnLettersAsync(int owner, params Guid[] ids)
    {
        await using var db = NewContext();
        return await new ReturnLettersHandler(new LetterRepository(db), db, Time)
            .Handle(new ReturnLettersCommand(ids, owner), CancellationToken.None);
    }

    public async Task<Result> DisconnectAsync(int userId)
    {
        await using var db = NewContext();
        return await new DisconnectMailboxHandler(new MailboxRepository(db), db)
            .Handle(new DisconnectMailboxCommand(userId), CancellationToken.None);
    }

    public async Task<MyMailboxDto> MyMailboxAsync(int userId)
    {
        await using var db = NewContext();
        return (await new GetMyMailboxHandler(db, Consent).Handle(new GetMyMailboxQuery(userId), CancellationToken.None)).Value;
    }

    public void Dispose() => _connection.Dispose();

    private async Task<Result<CardLettersDto>> CardAsync(CardTarget card, CardReader? reader = null,
        LetterDirection? direction = null)
    {
        await using var db = NewContext();
        return await new GetCardLettersHandler(Cards(db), db)
            .Handle(new GetCardLettersQuery(card, reader ?? Admin, direction), CancellationToken.None);
    }

    private CardResolver Resolver() => new(Customers, Leads);

    private CardLetters Cards(CorrespondenceDbContext db) => new(db, Customers, Leads, Resolver());
}
