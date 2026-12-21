using Counterparties.Application.Features.Customers.Commands.CreateCustomer;
using Counterparties.Application.Features.Customers.Commands.SaveCustomerContact;
using Counterparties.Application.Features.Customers.Shared.Inputs;
using Counterparties.Application.Abstractions.Customers;

namespace UnitTests.Counterparties.Customers;

public sealed class CustomerInputValidationTests
{
    [Test]
    public void NullExternalIdentityIsRejectedBeforeTheHandler()
    {
        var command = new CreateCustomerCommand(new CustomerInput("person", "Synthetic", null, null, [null!]), Guid.NewGuid(), new CustomerActor(17, false));
        Assert.That(new CreateCustomerValidator().Validate(command).IsValid, Is.False);
    }

    [Test]
    public void NullContactChannelIsRejectedBeforeTheHandler()
    {
        var command = new SaveCustomerContactCommand(Guid.NewGuid(), null, 1, new ContactInput("Synthetic", null, true, false, [null!]), Guid.NewGuid(), new CustomerActor(17, false));
        Assert.That(new SaveCustomerContactValidator().Validate(command).IsValid, Is.False);
    }

    [TestCase("багато", false)]
    [TestCase("100–40", false)]
    [TestCase("40–100", true)]
    [TestCase(null, true)]
    public void The_employee_count_is_a_number_or_a_range_in_Ukrainian(string? employees, bool valid)
    {
        var command = new CreateCustomerCommand(new CustomerInput("organization", "Папір-Мал ТОВ", null, null, [],
            new CustomerProfileInput("Виробництво паперу", employees)), Guid.NewGuid(), new CustomerActor(17, false));

        var result = new CreateCustomerValidator().Validate(command);

        Assert.That(result.IsValid, Is.EqualTo(valid));
        if (!valid) Assert.That(result.Errors.Single().ErrorMessage, Does.StartWith("Кількість працівників"));
    }

    [TestCase(0, false)]
    [TestCase(17, true)]
    [TestCase(null, true)]
    public void The_responsible_is_a_chosen_account_or_none(int? userId, bool valid)
    {
        var command = new CreateCustomerCommand(new CustomerInput("organization", "Папір-Мал ТОВ", null, null, [],
            Responsible: new CustomerResponsibleInput(userId)), Guid.NewGuid(), new CustomerActor(17, false));

        var result = new CreateCustomerValidator().Validate(command);

        Assert.That(result.IsValid, Is.EqualTo(valid));
        if (!valid) Assert.That(result.Errors.Single().ErrorMessage, Is.EqualTo("Оберіть відповідального менеджера зі списку."));
    }
}
