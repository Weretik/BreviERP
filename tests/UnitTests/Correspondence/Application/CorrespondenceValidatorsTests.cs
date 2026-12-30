using Correspondence.Application.Abstractions.Cards;
using Correspondence.Application.Features.Letters.Commands.AttachLetter;
using Correspondence.Application.Features.Letters.Commands.HideLetters;
using Correspondence.Application.Features.Letters.Commands.SyncMailboxLetters;
using Correspondence.Application.Features.Letters.Queries.GetCardLetters;
using Correspondence.Application.Features.Letters.Queries.GetUnsortedLetters;
using Correspondence.Application.Features.Letters.Shared.Cards;
using Correspondence.Application.Features.Mailboxes.Commands.CompleteMailboxConnect;
using Correspondence.Domain.Letters.Enums;

namespace UnitTests.Correspondence.Application;

public sealed class CorrespondenceValidatorsTests
{
    private static readonly CardTarget Client = new(Guid.NewGuid(), null);
    private static readonly CardReader Reader = new(7, false);

    [Test]
    public void A_card_is_a_client_or_a_lead_but_not_both_or_none()
    {
        Assert.Multiple(() =>
        {
            Assert.That(Client.IsOne, Is.True);
            Assert.That(new CardTarget(null, 5).IsOne, Is.True);
            Assert.That(new CardTarget(Guid.NewGuid(), 5).IsOne, Is.False);
            Assert.That(new CardTarget(null, null).IsOne, Is.False);
            Assert.That(new CardTarget(Guid.Empty, null).IsOne, Is.False);
            Assert.That(new CardTarget(null, 0).IsOne, Is.False);
            Assert.That(new AttachLetterValidator().Validate(new AttachLetterCommand(Guid.NewGuid(), new CardTarget(null, null), 7))
                .Errors.Single().ErrorMessage, Is.EqualTo(CardTarget.OneCard));
        });
    }

    [Test]
    public void Pages_directions_and_search_have_limits()
    {
        var card = new GetCardLettersValidator();
        var unsorted = new GetUnsortedLettersValidator();
        Assert.Multiple(() =>
        {
            Assert.That(card.Validate(new GetCardLettersQuery(Client, Reader)).IsValid, Is.True);
            Assert.That(card.Validate(new GetCardLettersQuery(Client, Reader, (LetterDirection)(-1))).IsValid, Is.False);
            Assert.That(card.Validate(new GetCardLettersQuery(Client, Reader, PageSize: 101)).IsValid, Is.False);
            Assert.That(unsorted.Validate(new GetUnsortedLettersQuery(7)).IsValid, Is.True);
            Assert.That(unsorted.Validate(new GetUnsortedLettersQuery(0)).IsValid, Is.False, "nobody signed in");
            Assert.That(unsorted.Validate(new GetUnsortedLettersQuery(7, Search: new string('а', 201))).IsValid, Is.False);
        });
    }

    [Test]
    public void One_to_a_hundred_letters_are_hidden_at_once()
    {
        var validator = new HideLettersValidator();
        Assert.Multiple(() =>
        {
            Assert.That(validator.Validate(new HideLettersCommand([Guid.NewGuid()], 7)).IsValid, Is.True);
            Assert.That(validator.Validate(new HideLettersCommand([], 7)).IsValid, Is.False);
            Assert.That(validator.Validate(new HideLettersCommand(
                Enumerable.Range(0, 101).Select(_ => Guid.NewGuid()).ToArray(), 7)).IsValid, Is.False);
        });
    }

    [Test]
    public void A_step_and_the_values_of_google_are_limited()
    {
        Assert.That(new SyncMailboxLettersValidator().Validate(new SyncMailboxLettersCommand([], 0)).IsValid, Is.False);
        Assert.That(new CompleteMailboxConnectValidator()
            .Validate(new CompleteMailboxConnectCommand(new string('a', 2001), null, null, null)).IsValid, Is.False);
        Assert.That(new CompleteMailboxConnectValidator()
            .Validate(new CompleteMailboxConnectCommand(null, null, null, null)).IsValid, Is.True, "the handler sends the person back");
    }
}
