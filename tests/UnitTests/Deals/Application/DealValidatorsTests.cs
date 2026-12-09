using Deals.Application.Features.Deals.Queries.GetDeal;
using Deals.Application.Features.Deals.Queries.GetDeals;
using FluentValidation.TestHelper;

namespace UnitTests.Deals.Application;

/// <summary>Input of the «Угоди» queries, with Ukrainian messages.</summary>
public sealed class DealValidatorsTests
{
    [Test]
    public void Defaults_are_valid()
    {
        new GetDealsValidator().TestValidate(new GetDealsQuery()).ShouldNotHaveAnyValidationErrors();
        new GetDealValidator().TestValidate(new GetDealQuery(Guid.NewGuid())).ShouldNotHaveAnyValidationErrors();
    }

    [Test]
    public void List_paging_search_stage_and_client_are_checked()
    {
        var result = new GetDealsValidator().TestValidate(new GetDealsQuery(0, 101, new string('a', 101),
            new string('a', 301), Guid.Empty));

        result.ShouldHaveValidationErrorFor(x => x.Page).WithErrorMessage("Номер сторінки має бути від 1.");
        result.ShouldHaveValidationErrorFor(x => x.PageSize).WithErrorMessage("На сторінці може бути від 1 до 100 угод.");
        result.ShouldHaveValidationErrorFor(x => x.Search).WithErrorMessage("Пошук може мати до 100 символів.");
        result.ShouldHaveValidationErrorFor(x => x.Stage).WithErrorMessage("Назва етапу може мати до 300 символів.");
        result.ShouldHaveValidationErrorFor(x => x.CustomerId).WithErrorMessage("Невідомий клієнт.");
    }

    [Test]
    public void A_card_needs_an_id() =>
        new GetDealValidator().TestValidate(new GetDealQuery(Guid.Empty))
            .ShouldHaveValidationErrorFor(x => x.Id).WithErrorMessage("Невідома угода.");
}
