using BuildingBlocks.Domain.Events;
using BuildingBlocks.Domain.Identifiers.People;
using Correspondence.Domain.Letters;
using Correspondence.Domain.Letters.Enums;
using Correspondence.Domain.Letters.Events;
using Correspondence.Domain.Letters.ValueObjects;
using Correspondence.Domain.Mailboxes;
using static UnitTests.Correspondence.Domain.LetterFactsBuilder;

namespace UnitTests.Correspondence.Domain;

/// <summary>MAIL-001 R-01–R-05, R-09.</summary>
public sealed class LetterTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 30, 10, 0, 0, TimeSpan.Zero);
    private static readonly MailboxId Vadym = MailboxId.New(Now);
    private static readonly MailboxId Nastia = MailboxId.New(Now);
    private static readonly UserId By = new(7);

    [Test]
    public void The_sender_is_the_counterpart_of_an_incoming_letter()
    {
        var letter = Letter.Receive(Received("g1", "Buyer@Client.UA"), Vadym, Own, Now).Value;

        Assert.Multiple(() =>
        {
            Assert.That(letter.Direction, Is.EqualTo(LetterDirection.Incoming));
            Assert.That(Counterparts(letter), Is.EqualTo(new[] { "buyer@client.ua" }));
            Assert.That(letter.Correspondents, Is.EqualTo("Клієнт buyer@client.ua"));
        });
    }

    [Test]
    public void Every_recipient_is_a_counterpart_of_an_outgoing_letter_except_colleagues()
    {
        var facts = Sent("g1", "vadym@brevi.test", ["a@client.ua", "nastia@brevi.test"], bcc: ["b@client.ua"]);

        var letter = Letter.Receive(facts, Vadym, Own, Now).Value;

        Assert.That(letter.Direction, Is.EqualTo(LetterDirection.Outgoing));
        Assert.That(Counterparts(letter), Is.EquivalentTo(new[] { "a@client.ua", "b@client.ua" }));
    }

    [Test]
    public void A_letter_from_a_known_mailbox_is_outgoing_even_in_the_copy_of_a_colleague()
    {
        var facts = Received("g1", "vadym@brevi.test", "a@client.ua");

        Assert.That(Letter.Receive(facts, Nastia, Own, Now).Value.Direction, Is.EqualTo(LetterDirection.Outgoing));
    }

    [Test]
    public void A_letter_between_colleagues_has_no_counterpart()
    {
        var letter = Letter.Receive(Sent("g1", "vadym@brevi.test", ["nastia@brevi.test"]), Vadym, Own, Now).Value;

        Assert.That(Counterparts(letter), Is.Empty);
    }

    [Test]
    public void A_sent_copy_replaces_the_facts_of_a_received_one()
    {
        var letter = Letter.Receive(Received("n1", "alias@brevi.test", "nastia@brevi.test", "<m@x>"), Nastia, Own, Now).Value;

        var added = letter.AddCopy(Sent("v1", "alias@brevi.test", ["nastia@brevi.test"], "<m@x>", ["a@client.ua"]), Vadym, Own);

        Assert.Multiple(() =>
        {
            Assert.That(added.Value, Is.True);
            Assert.That(letter.Direction, Is.EqualTo(LetterDirection.Outgoing));
            Assert.That(Counterparts(letter), Is.EqualTo(new[] { "a@client.ua" }));
            Assert.That(letter.Copies.Single(x => x.IsSource).MailboxId, Is.EqualTo(Vadym));
        });
    }

    [Test]
    public void A_colleague_whose_mailbox_was_connected_later_stops_being_a_counterpart()
    {
        HashSet<string> onlyVadym = ["vadym@brevi.test"];
        var letter = Letter.Receive(Sent("v1", "vadym@brevi.test", ["nastia@brevi.test"], "<m@x>"), Vadym, onlyVadym, Now).Value;
        Assert.That(Counterparts(letter), Is.EqualTo(new[] { "nastia@brevi.test" }));

        letter.AddCopy(Received("n1", "vadym@brevi.test", "nastia@brevi.test", "<m@x>"), Nastia, Own);

        Assert.That(Counterparts(letter), Is.Empty);
        Assert.That(letter.Correspondents, Is.Empty);
    }

    [Test]
    public void A_copy_that_is_known_changes_nothing()
    {
        var facts = Received("g1", "a@client.ua");
        var letter = Letter.Receive(facts, Vadym, Own, Now).Value;

        Assert.That(letter.AddCopy(facts, Vadym, Own).Value, Is.False);
        Assert.That((letter.Copies.Count, letter.Version), Is.EqualTo((1, 0)));
    }

    [Test]
    public void The_key_is_the_message_id_or_the_copy_itself()
    {
        var id = Vadym.Value;
        Assert.Multiple(() =>
        {
            Assert.That(LetterKey.Of(" <abc@x> ", id, "g1").Value, Is.EqualTo("abc@x"));
            Assert.That(LetterKey.Of(null, id, "g1").Value, Is.EqualTo($"gmail:{id:N}:g1"));
            Assert.That(LetterKey.Of(new string('a', 400), id, "g1").Value, Does.StartWith("sha256:").And.Length.EqualTo(71));
        });
    }

    [Test]
    public void Texts_are_cut_and_cleaned()
    {
        var facts = Received("g1", "a@client.ua", subject: new string('я', 499) + "😀") with { Body = "a\0b" };

        var letter = Letter.Receive(facts, Vadym, Own, Now).Value;

        Assert.That((letter.Subject.Length, letter.Body), Is.EqualTo((499, "ab")));
    }

    [Test]
    public void Broken_addresses_are_left_out_and_broken_letters_refused()
    {
        var odd = Letter.Receive(Received("g1", "undisclosed-recipients"), Vadym, Own, Now);

        Assert.That(Counterparts(odd.Value), Is.Empty);
        Assert.That(Letter.Receive(Received("g1", "a@b.c") with { SentAt = default }, Vadym, Own, Now).IsFailure, Is.True);
        Assert.That(Letter.Receive(Received("", "a@b.c"), Vadym, Own, Now).IsFailure, Is.True);
    }

    [Test]
    public void Files_are_listed_and_pictures_of_the_signature_do_not_count_as_files()
    {
        var facts = Received("g1", "a@client.ua") with
        {
            Attachments = [new("2", "logo.png", "image/png", 10, true), new("3", null, "Application/PDF", 20, false)]
        };

        var letter = Letter.Receive(facts, Vadym, Own, Now).Value;
        var logoOnly = Letter.Receive(facts with { Attachments = [facts.Attachments[0]] }, Vadym, Own, Now).Value;

        Assert.That(letter.Attachments.Last().FileName, Is.EqualTo("файл"));
        Assert.That(letter.Attachments.Last().ContentType, Is.EqualTo("application/pdf"));
        Assert.That((letter.HasFiles, logoOnly.HasFiles), Is.EqualTo((true, false)));
    }

    [Test]
    public void The_owner_attaches_and_takes_back_and_a_repeat_changes_nothing()
    {
        var letter = Letter.Receive(Received("g1", "a@client.ua"), Vadym, Own, Now).Value;
        var card = LetterCard.Customer(new CustomerId(5));

        Assert.That(letter.AttachTo(card, "ТОВ Ромашка", By, Now), Is.True);
        Assert.That(letter.AttachTo(card, "ТОВ Ромашка", By, Now), Is.False);
        Assert.That(letter.Hide(By, Now).Error, Is.EqualTo(LetterErrors.AttachedNotHidden));
        Assert.That(letter.Return(By, Now), Is.True);
        Assert.That(letter.Return(By, Now), Is.False);
        Assert.That(letter.AttachedCustomerId, Is.Null);
        Assert.That(((IHasDomainEvents)letter).DomainEvents.Cast<LetterMoved>().Select(x => x.Kind),
            Is.EqualTo(new[] { LetterMove.Attached, LetterMove.Returned }));
    }

    [Test]
    public void Hiding_and_returning_is_not_journalled()
    {
        var letter = Letter.Receive(Received("g1", "news@shop.ua"), Vadym, Own, Now).Value;

        Assert.That(letter.Hide(By, Now).Value, Is.True);
        Assert.That(letter.Hide(By, Now).Value, Is.False);
        Assert.That(letter.Return(By, Now), Is.True);
        Assert.That(((IHasDomainEvents)letter).DomainEvents, Is.Empty);
    }

    [TestCase("A@B.ua", "a@b.ua")]
    [TestCase(" x.y+z@mail.com ", "x.y+z@mail.com")]
    public void Addresses_are_compared_in_lower_case(string typed, string expected) =>
        Assert.That(EmailAddress.Create(typed).Value.Value, Is.EqualTo(expected));

    [TestCase(null)]
    [TestCase("a@")]
    [TestCase("@b")]
    [TestCase("a@b@c")]
    [TestCase("a b@c")]
    public void An_address_needs_two_parts(string? typed) => Assert.That(EmailAddress.Create(typed).IsFailure, Is.True);

    private static string[] Counterparts(Letter letter) =>
        letter.Addresses.Where(x => x.IsCounterpart).Select(x => x.Address).ToArray();
}
