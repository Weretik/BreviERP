using BuildingBlocks.Application.Idempotency;
using Crm.Domain.Quotes;
using Crm.Application.Features.Quotes.Shared;
using Crm.Application.Features.Quotes.Shared.Access;
using Crm.Application.Features.Quotes.Shared.Building;
using Crm.Application.Features.Quotes.Shared.Introductions;
using Crm.Application.Features.Quotes.Shared.Introductions.Building;
using Crm.Application.Features.Quotes.Shared.Mapping;
using Crm.Application.Abstractions.Quotes;
using Crm.Domain.Quotes.Enums;
using BuildingBlocks.Application;

using Crm.Application.Abstractions.Customers;

namespace Crm.Application.Features.Quotes.Commands.CreateQuoteIntroduction;

public sealed class CreateQuoteIntroductionHandler(
    IQuoteStore store, IQuoteStaffReader staff, QuoteIntroductionBuilder builder, QuoteNumbering numbering, ICrmCustomerReader customers,
    TimeProvider clock)
    : ICommandHandler<CreateQuoteIntroductionCommand, Result<QuoteResponse>>
{
    public async ValueTask<Result<QuoteResponse>> Handle(CreateQuoteIntroductionCommand command,
        CancellationToken cancellationToken)
    {
        var author = await staff.PersonAsync(command.Actor, cancellationToken);
        if (author is null) return Result.Forbidden(QuoteMessages.ActorUnknown);

        var now = clock.GetUtcNow();
        var input = command.Input;
        var introduction = input.ToIntroduction();
        var customer = await customers.ResolveCustomerAsync(input.CustomerPublicId, cancellationToken);
        if (!customer.IsSuccess) return customer.Map(_ => default(QuoteResponse)!);
        var request = RequestKeys.Of(input.RequestId, command with { Input = input with { RequestId = null } });
        var added = await numbering.AddAsync(now, request, async number =>
        {
            var items = await builder.BuildAsync(introduction, input.Pages, [], author, now, cancellationToken);
            if (!items.IsSuccess) return items.Map(_ => default(Quote)!);
            var created = Quote.Create(number, QuoteKind.Introduction, author, input.ToHeader(customer.Value), items.Value, now,
                request);
            if (created.IsFailure) return created.Error!.ToResult<Quote>();
            var introduced = created.Value.SetIntroduction(introduction);
            return introduced.IsSuccess ? Result.Success(created.Value) : introduced.Error!.ToResult<Quote>();
        }, cancellationToken);
        return added.Map(quote => quote.ToResponse());
    }
}
