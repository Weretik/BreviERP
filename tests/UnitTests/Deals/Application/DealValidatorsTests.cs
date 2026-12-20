using Deals.Application.Features.Deals.Commands.CreateDeal;
using Deals.Application.Features.Deals.Commands.EditDeal;
using Deals.Application.Features.Deals.Commands.Shared;
using Deals.Application.Features.Deals.Queries.GetDeal;
using Deals.Application.Features.Deals.Queries.GetDeals;
using FluentValidation.TestHelper;

namespace UnitTests.Deals.Application;

/// <summary>Input of the «Угоди» queries and forms, with Ukrainian messages.</summary>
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
    public void List_responsible_and_period_are_checked()
    {
        var result = new GetDealsValidator().TestValidate(new GetDealsQuery(ResponsibleUserId: 0,
            OpenedFrom: new DateOnly(2026, 12, 8), OpenedTo: new DateOnly(2026, 12, 7)));

        result.ShouldHaveValidationErrorFor(x => x.ResponsibleUserId).WithErrorMessage("Невідомий відповідальний.");
        result.ShouldHaveValidationErrorFor(x => x.OpenedTo)
            .WithErrorMessage("Кінець періоду не може бути раніше за початок.");
        new GetDealsValidator().TestValidate(new GetDealsQuery(OpenedFrom: new DateOnly(2026, 12, 7),
            OpenedTo: new DateOnly(2026, 12, 7))).ShouldNotHaveAnyValidationErrors();
    }

    [Test]
    public void A_card_needs_an_id() =>
        new GetDealValidator().TestValidate(new GetDealQuery(Guid.Empty))
            .ShouldHaveValidationErrorFor(x => x.Id).WithErrorMessage("Невідома угода.");

    [Test]
    public void A_new_deal_needs_a_client_and_the_form_is_checked()
    {
        var input = new DealInput("", null, 0, null, null, -1m, "гривня", -1m, null, null, null, null,
            [new DealLineInput("", new string('1', 101), -1m, -2m)]);

        var result = new CreateDealValidator().TestValidate(new CreateDealCommand(input, Guid.Empty));

        result.ShouldHaveValidationErrorFor("Input.Title").WithErrorMessage("Угода має мати назву.");
        result.ShouldHaveValidationErrorFor("Input.CustomerId").WithErrorMessage("Оберіть клієнта.");
        result.ShouldHaveValidationErrorFor("Input.ResponsibleUserId").WithErrorMessage("Невідомий відповідальний.");
        result.ShouldHaveValidationErrorFor("Input.RetroBonus").WithErrorMessage("Ретробонус не може бути від'ємним.");
        result.ShouldHaveValidationErrorFor("Input.Total").WithErrorMessage("Сума угоди не може бути від'ємною.");
        result.ShouldHaveValidationErrorFor("Input.Currency")
            .WithErrorMessage("Валюта угоди має бути кодом із трьох латинських літер, наприклад UAH.");
        result.ShouldHaveValidationErrorFor("Input.Lines[0].Title").WithErrorMessage("Рядок угоди має мати назву.");
        result.ShouldHaveValidationErrorFor("Input.Lines[0].Sku").WithErrorMessage("Код товару може мати до 100 символів.");
        result.ShouldHaveValidationErrorFor("Input.Lines[0].Quantity")
            .WithErrorMessage("Кількість у рядку угоди не може бути від'ємною.");
        result.ShouldHaveValidationErrorFor("Input.Lines[0].Price")
            .WithErrorMessage("Ціна в рядку угоди не може бути від'ємною.");
        result.ShouldHaveValidationErrorFor(x => x.RequestId).WithErrorMessage("Невідомий ідентифікатор запиту.");
    }

    [Test]
    public void An_edit_needs_a_deal_and_a_version_but_may_keep_no_client()
    {
        var input = new DealInput("Угода", null, null, null, null, 0m, null, 0m, null, null, null, null, []);

        new EditDealValidator().TestValidate(new EditDealCommand(Guid.NewGuid(), 0, input)).ShouldNotHaveAnyValidationErrors();
        var result = new EditDealValidator().TestValidate(new EditDealCommand(Guid.Empty, -1, input));
        result.ShouldHaveValidationErrorFor(x => x.Id).WithErrorMessage("Невідома угода.");
        result.ShouldHaveValidationErrorFor(x => x.Version).WithErrorMessage("Невідома версія угоди. Оновіть сторінку.");
    }
}
