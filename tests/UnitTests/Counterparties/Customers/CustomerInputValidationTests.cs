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
}
