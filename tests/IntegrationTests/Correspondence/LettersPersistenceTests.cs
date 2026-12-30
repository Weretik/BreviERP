using Ardalis.Result;
using Correspondence.Application.Abstractions.Cards;
using Correspondence.Application.Features.Letters.Commands.AttachLetter;
using Correspondence.Application.Features.Letters.Commands.HideLetters;
using Correspondence.Application.Features.Letters.Commands.SyncMailboxLetters;
using Correspondence.Application.Features.Letters.Queries.GetCardLetters;
using Correspondence.Application.Features.Letters.Queries.GetUnsortedLetters;
using Correspondence.Application.Features.Letters.Shared.Cards;
using Correspondence.Application.Features.Mailboxes.Commands.CompleteMailboxConnect;
using Counterparties.Application.Abstractions.Customers;
using Counterparties.Application.Abstractions.Customers.Views;
using Counterparties.Application.Features.Customers.Commands.CreateCustomer;
using Counterparties.Application.Features.Customers.Commands.MergeCustomers;
using Counterparties.Application.Features.Customers.Commands.SaveCustomerContact;
using Counterparties.Application.Features.Customers.Shared.Inputs;
using Crm.Application.Features.Leads.Commands.ConvertLead;
using Crm.Application.Features.Leads.Commands.CreateLead;
using Crm.Application.Features.Leads.Queries.GetLead;
using Crm.Application.Features.Leads.Shared;
using Crm.Application.Features.Leads.Shared.Access;

namespace IntegrationTests.Correspondence;

/// <summary>
/// «Листування» over real leads, clients and PostgreSQL (MAIL-001): the first migration, addresses in the free texts of
/// a lead and in the contacts of a client, reading twice, merged clients, a lead that became a client, word search and sorting.
/// </summary>
[NonParallelizable]
public sealed class LettersPersistenceTests
{
    private const int Manager = 22;
    /// <summary>The one manager the office knows.</summary>
    internal const int Seller = 17;
    private static readonly CardReader Admin = new(1, true);
    private static readonly CustomerActor Director = new(1, true);
    private OfficeDatabase _office = null!;

    [SetUp]
    public async Task SetUp() => _office = await OfficeDatabase.CreateAsync();

    [TearDown]
    public async Task TearDown()
    {
        if (_office is not null) await _office.DisposeAsync();
    }

    private async Task<long> LeadAsync(string company, string? email, string? whomToCall = null)
    {
        var lead = await _office.SendAsync(new CreateLeadCommand(new LeadActor(1, true),
            new CreateLeadInput(Guid.NewGuid(), company, "0501112233", email, null, null, whomToCall, null, false)));
        Assert.That(lead.IsSuccess, Is.True, string.Join(",", lead.Errors));
        return lead.Value.Id;
    }

    private async Task<CustomerDetail> ClientAsync(string name, params string[] emails)
    {
        var client = await _office.SendAsync(new CreateCustomerCommand(new CustomerInput("organization", name, null, null, []),
            Guid.NewGuid(), Director));
        Assert.That(client.IsSuccess, Is.True, string.Join(",", client.Errors.Concat(client.ValidationErrors.Select(x => x.ErrorMessage))));
        foreach (var email in emails)
        {
            client = await _office.SendAsync(new SaveCustomerContactCommand(client.Value.PublicId, null, client.Value.Revision,
                new ContactInput("Контакт " + email, null, true, client.Value.Contacts.Count == 0,
                    [new ContactChannelInput("email", email)]), Guid.NewGuid(), Director));
            Assert.That(client.IsSuccess, Is.True, string.Join(",", client.Errors));
        }

        return client.Value;
    }

    private async Task<int> ReadAsync()
    {
        var added = 0;
        var done = new List<Guid>();
        while ((await _office.SendAsync(new SyncMailboxLettersCommand(done))).Value is { MailboxId: { } mailbox } step)
        {
            added += step.Added;
            if (step.Finished) done.Add(mailbox);
        }

        return added;
    }

    private async Task ConnectAsync() => Assert.That((await _office.SendAsync(new CompleteMailboxConnectCommand("code",
        _office.ProtectState(Manager), null, Manager))).Value, Is.EqualTo("connected:"));

    private async Task<CardLettersDto> CardAsync(CardTarget card) =>
        (await _office.AskAsync(new GetCardLettersQuery(card, Admin))).Value;

    private async Task<UnsortedLettersDto> UnsortedAsync(string? search = null) =>
        (await _office.AskAsync(new GetUnsortedLettersQuery(Manager, false, search))).Value;

    [Test]
    public async Task Letters_find_the_lead_the_client_and_the_unsorted_list_and_are_read_once()
    {
        var at = DateTimeOffset.UtcNow.AddHours(-3);
        var lead = await LeadAsync("Нова швачка", "First@Lead.ua", "Олена, second@lead.ua, 050 111 22 33");
        var client = await ClientAsync("Альфа", "Main@Alfa.ua", "buh@alfa.ua");
        var other = await ClientAsync("Бета", "shared@group.ua");
        await ClientAsync("Гамма", "shared@group.ua");
        _office.Mail.Letters.AddRange([
            _office.Mail.Outgoing("1", "first@lead.ua", "Пропозиція", at), _office.Mail.Incoming("2", "second@LEAD.ua", "Відповідь", at.AddHours(1)),
            _office.Mail.Incoming("3", "BUH@alfa.ua", "Рахунок", at.AddDays(-40)), _office.Mail.Incoming("4", "shared@group.ua", "Спільна адреса", at),
            _office.Mail.Incoming("5", "new@unknown.ua", "Комір'я 100% бавовна", at)]);
        await ConnectAsync();

        Assert.That(await ReadAsync(), Is.EqualTo(5));
        Assert.That(await ReadAsync(), Is.Zero);

        var leadLetters = await CardAsync(new CardTarget(null, lead));
        Assert.That(leadLetters.Items.Select(x => (x.Subject, x.Direction)), Is.EqualTo(new[] { ("Відповідь", "incoming"), ("Пропозиція", "outgoing") }));
        Assert.That((await CardAsync(new CardTarget(client.PublicId, null))).Items.Single().Subject, Is.EqualTo("Рахунок"));

        var unsorted = await UnsortedAsync();
        Assert.That(unsorted.Total, Is.EqualTo(2));
        var shared = unsorted.Items.Single(x => x.Cards.Count > 0);
        Assert.That(shared.Cards.Select(x => x.Name), Is.EqualTo(new[] { "Бета", "Гамма" }));
        Assert.That((await UnsortedAsync("бавовна комір’я")).Total, Is.EqualTo(1), "words in any order, any apostrophe");
        Assert.That((await UnsortedAsync("100% unknown коваль")).Total, Is.EqualTo(1));
        Assert.That((await UnsortedAsync("100_")).Total, Is.Zero);

        var attach = new AttachLetterCommand(shared.Letter.Id, new CardTarget(other.PublicId, null), Manager);
        Assert.That((await _office.SendAsync(attach)).IsSuccess, Is.True);
        Assert.That((await _office.SendAsync(attach)).IsSuccess, Is.True, "a repeat");
        Assert.That((await CardAsync(new CardTarget(other.PublicId, null))).Total, Is.EqualTo(1));
        var left = (await UnsortedAsync()).Items.Single().Letter.Id;
        Assert.That((await _office.SendAsync(new HideLettersCommand([left], Manager))).IsSuccess, Is.True);
        Assert.That((await UnsortedAsync()).Total, Is.Zero);
    }

    [Test]
    public async Task A_merged_client_brings_its_letters_and_those_attached_to_it()
    {
        var at = DateTimeOffset.UtcNow.AddHours(-3);
        var kept = await ClientAsync("Альфа");
        var victim = await ClientAsync("Альфа, копія", "a@alfa.ua");
        _office.Mail.Letters.AddRange([_office.Mail.Incoming("1", "a@alfa.ua", "За адресою", at), _office.Mail.Incoming("2", "x@y.ua", "Рукою", at)]);
        await ConnectAsync();
        await ReadAsync();
        await _office.SendAsync(new AttachLetterCommand((await UnsortedAsync()).Items.Single().Letter.Id, new CardTarget(victim.PublicId, null), Manager));

        var merged = await _office.SendAsync(new MergeCustomersCommand(kept.PublicId, victim.PublicId, kept.Revision, victim.Revision,
            "Дублікат", Guid.NewGuid(), Director));
        Assert.That(merged.IsSuccess, Is.True, string.Join(",", merged.Errors));

        Assert.That((await CardAsync(new CardTarget(kept.PublicId, null))).Total, Is.EqualTo(2));
        Assert.That((await UnsortedAsync()).Total, Is.Zero);
        Assert.That((await _office.AskAsync(new GetCardLettersQuery(new CardTarget(victim.PublicId, null), Admin))).Status,
            Is.EqualTo(ResultStatus.NotFound));
    }

    [Test]
    public async Task Letters_of_a_lead_stay_when_it_becomes_a_client()
    {
        var at = DateTimeOffset.UtcNow.AddHours(-3);
        var lead = await LeadAsync("Нова швачка", "first@lead.ua", "Олена, second@lead.ua");
        var client = await ClientAsync("Швачка");
        _office.Mail.Letters.AddRange([_office.Mail.Outgoing("1", "first@lead.ua", "Пропозиція", at),
            _office.Mail.Incoming("2", "second@lead.ua", "Відповідь", at), _office.Mail.Incoming("3", "x@y.ua", "Рукою", at)]);
        await ConnectAsync();
        await ReadAsync();
        await _office.SendAsync(new AttachLetterCommand((await UnsortedAsync()).Items.Single().Letter.Id, new CardTarget(null, lead), Manager));

        var version = (await _office.AskAsync(new GetLeadQuery(new LeadActor(1, true), lead))).Value.Version;
        var converted = await _office.SendAsync(new ConvertLeadCommand(new LeadActor(Seller, true), lead,
            new ConvertLeadInput(Guid.NewGuid(), version, client.PublicId, null, Seller, false)));
        Assert.That(converted.IsSuccess, Is.True, string.Join(",", converted.Errors.Concat(converted.ValidationErrors.Select(x => x.ErrorMessage))));

        Assert.That((await CardAsync(new CardTarget(client.PublicId, null))).Total, Is.EqualTo(3));
        Assert.That((await CardAsync(new CardTarget(null, lead))).Total, Is.EqualTo(3), "the lead card keeps them too");
        Assert.That((await UnsortedAsync()).Total, Is.Zero);
    }

    [Test]
    public async Task Two_consents_at_once_leave_one_mailbox()
    {
        var state = _office.ProtectState(Manager);
        var answers = await Task.WhenAll(Enumerable.Range(0, 2).Select(_ =>
            _office.SendAsync(new CompleteMailboxConnectCommand("code", state, null, Manager))));

        Assert.That(answers.Select(x => x.Value), Has.Some.EqualTo("connected:"));
        Assert.That(answers.All(x => x.Value is "connected:" or "error:twice"), Is.True, string.Join(",", answers.Select(x => x.Value)));
        Assert.That((await _office.SendAsync(new SyncMailboxLettersCommand([]))).Value.MailboxId, Is.Not.Null);
    }
}
