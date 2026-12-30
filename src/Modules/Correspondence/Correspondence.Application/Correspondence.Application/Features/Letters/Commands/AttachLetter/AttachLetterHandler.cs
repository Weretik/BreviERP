using BuildingBlocks.Application.Idempotency;
using Correspondence.Application.Abstractions.Cards;
using Correspondence.Application.Features.Letters.Shared;

namespace Correspondence.Application.Features.Letters.Commands.AttachLetter;

/// <summary>A repeat of the same choice writes nothing; the row version guards two choices at once.</summary>
public sealed class AttachLetterHandler(ILetterRepository letters, ICustomerCards customers, ILeadCards leads,
    ICorrespondenceDbContext db, TimeProvider time) : ICommandHandler<AttachLetterCommand, Result>
{
    public async ValueTask<Result> Handle(AttachLetterCommand command, CancellationToken cancellationToken)
    {
        var owner = new UserId(command.OwnerId);
        var letter = (await letters.ListOwnAsync(owner, [new LetterId(command.Id)], cancellationToken)).SingleOrDefault();
        if (letter is null) return LetterErrors.NotFound.ToResult();

        LetterCard card;
        string name;
        if (command.Card.CustomerId is { } customerId)
        {
            if (await customers.FindActiveAsync(customerId, cancellationToken) is not { } customer)
                return Result.NotFound(LetterMessages.CustomerNotFound);
            (card, name) = (LetterCard.Customer(customer.Id), customer.Name);
        }
        else
        {
            if (await leads.FindAsync(new LeadId(command.Card.LeadId!.Value), cancellationToken) is not { } lead)
                return Result.NotFound(LetterMessages.LeadNotFound);
            (card, name) = (LetterCard.Lead(lead.Id), lead.Name);
        }

        if (!letter.AttachTo(card, name, owner, time.GetUtcNow())) return Result.NoContent();
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.IsRace())
        {
            return Result.Conflict(LetterMessages.Concurrent);
        }

        return Result.NoContent();
    }
}
